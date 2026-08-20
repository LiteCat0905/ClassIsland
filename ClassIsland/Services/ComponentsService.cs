using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using ClassIsland.Core;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Abstractions.Services;
using ClassIsland.Core.Abstractions.Services.Management;
using ClassIsland.Core.Models.Components;
using ClassIsland.Core.Services.Registry;
using ClassIsland.Shared;
using ClassIsland.Shared.Helpers;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using Sentry;

namespace ClassIsland.Services;

using ComponentSettingsList = ObservableCollection<ComponentSettings>;

public class ComponentsService : ObservableRecipient, IComponentsService
{
    public static readonly string ComponentSettingsPath = Path.Combine(CommonDirectories.AppConfigPath, "ComponentLayouts/");

    private ComponentProfile _currentComponents = new();
    private IReadOnlyList<string> _componentConfigs = new List<string>();
    private readonly SemaphoreSlim _managementConfigLock = new(1, 1);
    private readonly NotifyCollectionChangedEventHandler _localCollectionChangedHandler;
    private readonly PropertyChangedEventHandler _localPropertyChangedHandler;
    private readonly HashSet<INotifyCollectionChanged> _localCollectionSources = [];
    private readonly HashSet<INotifyPropertyChanged> _localPropertySources = [];

    public static ComponentProfile DefaultComponentProfile { get; } = new()
    {
        Lines =
        {
            new MainWindowLineSettings()
            {
                Children =
                {
                    new ComponentSettings
                    {
                        Id = "df3f8295-21f6-482e-bada-fa0e5f14bb66"
                    },
                    new ComponentSettings
                    {
                        Id = "1db2017d-e374-4bc6-9d57-0b4adf03a6b8"
                    }
                }
            }
        }
    };

    private string SelectedConfigFullPath =>
        Path.GetFullPath(Path.Combine(ComponentSettingsPath, SettingsService.Settings.CurrentComponentConfig + ".json"));

    private string CurrentConfigFullPath =>
        Path.GetFullPath(Path.Combine(ComponentSettingsPath, CurrentConfigName + ".json"));

    private SettingsService SettingsService { get; }
    public ILogger<ComponentsService> Logger { get; }
    public IManagementService ManagementService { get; }

    private string CurrentConfigName { get; set; } = "Default";

    public ComponentsService(SettingsService settingsService, ILogger<ComponentsService> logger, IManagementService managementService)
    {
        SettingsService = settingsService;
        Logger = logger;
        ManagementService = managementService;
        _localCollectionChangedHandler = LocalCollectionOnCollectionChanged;
        _localPropertyChangedHandler = LocalPropertyOnPropertyChanged;
        SettingsService.Settings.PropertyChanged += SettingsOnPropertyChanged;

        if (!Directory.Exists(ComponentSettingsPath))
        {
            Directory.CreateDirectory(ComponentSettingsPath);
        }

        RefreshConfigs();
        LoadLocalConfig();
        RefreshConfigs();
    }

    private void SettingsOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SettingsService.Settings.CurrentComponentConfig) || IsManagementMode)
            return;

        SaveConfig();
        LoadLocalConfig();
    }

    public async Task LoadManagementConfig()
    {
        await _managementConfigLock.WaitAsync();
        try
        {
            if (!ManagementService.IsManagementEnabled || !ManagementService.Policy.EnforceComponentLayouts)
            {
                if (IsManagementMode)
                {
                    await ActivateOnUiThreadAsync(LoadSelectedLocalConfig(), false);
                }
                return;
            }

            ComponentProfile? profile = null;

            if (ManagementService.Connection != null && ManagementService.Manifest.ComponentsSource
                    .IsNewerAndNotNull(ManagementService.Versions.ComponentsVersion))
            {
                try
                {
                    profile = await ManagementService.Connection.SaveJsonAsync<ComponentProfile>(
                        ManagementService.Manifest.ComponentsSource.Value!,
                        Management.ManagementService.ManagementComponentsPath);
                    ManagementService.Versions.ComponentsVersion = ManagementService.Manifest.ComponentsSource.Version;
                    ManagementService.SaveSettings();
                }
                catch (Exception e)
                {
                    Logger.LogError(e, "无法从集控拉取组件配置");
                }
            }

            if (profile == null && File.Exists(Management.ManagementService.ManagementComponentsPath))
            {
                try
                {
                    profile = ConfigureFileHelper.LoadConfigUnWrapped<ComponentProfile>(
                        Management.ManagementService.ManagementComponentsPath);
                }
                catch (Exception e)
                {
                    Logger.LogError(e, "无法读取集控组件缓存，将使用安全默认布局");
                }
            }

            if (profile == null)
            {
                Logger.LogError("集控要求使用组件布局，但没有可用的远端配置或缓存。");
                profile = ConfigureFileHelper.CopyObject(DefaultComponentProfile);
            }

            await ActivateOnUiThreadAsync(profile, true);
        }
        finally
        {
            _managementConfigLock.Release();
        }
    }

    private ComponentProfile LoadSelectedLocalConfig()
    {
        if (!File.Exists(SelectedConfigFullPath))
        {
            return ConfigureFileHelper.CopyObject(DefaultComponentProfile);
        }

        return ConfigureFileHelper.LoadConfig<ComponentProfile>(SelectedConfigFullPath);
    }

    private void LoadLocalConfig()
    {
        var configPathExists = File.Exists(SelectedConfigFullPath);
        ActivateConfig(LoadSelectedLocalConfig(), false);
        if (!configPathExists)
        {
            SaveConfig();
        }
    }

    private async Task ActivateOnUiThreadAsync(ComponentProfile profile, bool isManagementMode)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            ActivateConfig(profile, isManagementMode);
            return;
        }

        await Dispatcher.UIThread.InvokeAsync(() => ActivateConfig(profile, isManagementMode));
    }

    private void ActivateConfig(ComponentProfile profile, bool isManagementMode)
    {
        DetachLocalSources();
        IsManagementMode = isManagementMode;
        if (isManagementMode)
        {
            CloseEditModeOnUiThread();
        }
        CurrentConfigName = SettingsService.Settings.CurrentComponentConfig;
        CurrentComponents = profile;
        InitializeComponents();

        if (!IsManagementMode)
        {
            AttachLocalSources(CurrentComponents);
        }
    }

    private void AttachLocalSources(ComponentProfile profile)
    {
        SubscribePropertySource(profile);
        SubscribeCollectionSource(profile.Lines);
        foreach (var line in profile.Lines)
        {
            AttachLineSources(line);
        }
    }

    private void AttachLineSources(MainWindowLineSettings line)
    {
        SubscribePropertySource(line);
        SubscribeCollectionSource(line.Children);
        foreach (var component in line.Children)
        {
            AttachComponentSources(component);
        }
    }

    private void AttachComponentSources(ComponentSettings component)
    {
        SubscribePropertySource(component);
        if (component.Settings is INotifyPropertyChanged settings)
        {
            SubscribePropertySource(settings);
        }

        if (component.Children is not { } children)
        {
            return;
        }

        SubscribeCollectionSource(children);
        foreach (var child in children)
        {
            AttachComponentSources(child);
        }
    }

    private void SubscribeCollectionSource(INotifyCollectionChanged source)
    {
        if (_localCollectionSources.Add(source))
        {
            source.CollectionChanged += _localCollectionChangedHandler;
        }
    }

    private void SubscribePropertySource(INotifyPropertyChanged source)
    {
        if (_localPropertySources.Add(source))
        {
            source.PropertyChanged += _localPropertyChangedHandler;
        }
    }

    private void CloseEditModeOnUiThread()
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(CloseEditModeOnUiThread);
            return;
        }

        if (AppBase.Current.MainWindow is MainWindow mainWindow && mainWindow.ViewModel.IsEditMode)
        {
            mainWindow.ViewModel.IsEditMode = false;
        }
    }

    private void DetachLocalSources()
    {
        foreach (var source in _localCollectionSources)
        {
            source.CollectionChanged -= _localCollectionChangedHandler;
        }
        _localCollectionSources.Clear();

        foreach (var source in _localPropertySources)
        {
            source.PropertyChanged -= _localPropertyChangedHandler;
        }
        _localPropertySources.Clear();
    }

    private void LocalCollectionOnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            DetachLocalSources();
            AttachLocalSources(CurrentComponents);
        }
        else
        {
            if (e.NewItems == null)
            {
                SaveConfig();
                return;
            }

            foreach (var item in e.NewItems)
            {
                switch (item)
                {
                    case MainWindowLineSettings line:
                        AttachLineSources(line);
                        break;
                    case ComponentSettings component:
                        AttachComponentSources(component);
                        break;
                }
            }
        }
        SaveConfig();
    }

    private void LocalPropertyOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is ComponentSettings && e.PropertyName == nameof(ComponentSettings.Settings))
        {
            DetachLocalSources();
            AttachLocalSources(CurrentComponents);
        }
        SaveConfig();
    }

    private void InitializeComponents()
    {
        var migrated = false;
        foreach (var i in CurrentComponents.Lines.SelectMany(x => x.Children))
        {
            if (!ComponentRegistryService.MigrationPairs.TryGetValue(new Guid(i.Id), out var targetGuid))
            {
                if (i.AssociatedComponentInfo.ComponentType != null)
                    LoadComponentSettings(i, i.AssociatedComponentInfo.ComponentType.BaseType!);
                continue;
            }

            Logger.LogInformation("迁移组件 {} -> {}", i.Id, targetGuid);
            i.IsMigrated = true;
            i.MigrationSource = new Guid(i.Id);
            i.Id = targetGuid.ToString();
            migrated = true;
        }

        if (migrated)
        {
            SaveConfig();
        }
    }

    public void SaveConfig()
    {
        if (IsManagementMode)
        {
            return;
        }

        ConfigureFileHelper.SaveConfig(CurrentConfigFullPath, CurrentComponents);
    }

    public IReadOnlyList<string> ComponentConfigs
    {
        get => _componentConfigs;
        set
        {
            if (Equals(value, _componentConfigs)) return;
            _componentConfigs = value;
            OnPropertyChanged();
        }
    }

    public void RefreshConfigs()
    {
        ComponentConfigs = Directory.GetFiles(ComponentSettingsPath, "*.json").Select(Path.GetFileNameWithoutExtension).SkipWhile(x => x is null).ToList()!;
    }

    private bool _isManagementMode;

    public bool IsManagementMode
    {
        get => _isManagementMode;
        private set
        {
            if (value == _isManagementMode) return;
            _isManagementMode = value;
            OnPropertyChanged();
        }
    }

    public ComponentProfile CurrentComponents
    {
        get => _currentComponents;
        set
        {
            if (Equals(value, _currentComponents)) return;
            _currentComponents = value;
            OnPropertyChanged();
        }
    }

    public ComponentBase? GetComponent(ComponentSettings settings, bool isSettings)
    {
        var sb = Stopwatch.StartNew();
        var type = isSettings ? settings.AssociatedComponentInfo.SettingsType : settings.AssociatedComponentInfo.ComponentType;
        if (type == null)
        {
            return null;
        }

        var c = IAppHost.Host?.Services.GetService(type);
        if (c is not ComponentBase component)
        {
            return null;
        }

        var baseType = type.BaseType;
        var migrated = settings.IsMigrated && !isSettings;
        if (migrated)
        {
            if (baseType?.GetGenericArguments().Length > 0)
            {
                var settingsType = baseType.GetGenericArguments().First();
                var componentSettings = Activator.CreateInstance(settingsType);
                settings.Settings = componentSettings;
                component.SettingsInternal = componentSettings;
            }
            component.OnMigrated(settings.MigrationSource, settings.Settings);
        }
        if (baseType?.GetGenericArguments().Length > 0 && !migrated)
        {
            var componentSettings = LoadComponentSettings(settings, baseType);

            component.SettingsInternal = componentSettings;
        }
        sb.Stop();
        if (sb.Elapsed >= TimeSpan.FromMilliseconds(500))
        {
            Logger.LogWarning("组件 {}/{} ({}) 初始化消耗了太长时间，耗时为 {}ms", settings.Id, isSettings ? "settings" : "component", settings.AssociatedComponentInfo.Name, sb.ElapsedMilliseconds);
        }
        return component;
    }

    internal static object? LoadComponentSettings(ComponentSettings settings, Type baseType)
    {
        var settingsType = baseType.GetGenericArguments().FirstOrDefault();
        if (settingsType == null)
        {
            return null;
        }
        var componentSettings = settings.Settings ?? Activator.CreateInstance(settingsType);
        if (componentSettings is JsonElement json)
        {
            componentSettings = json.Deserialize(settingsType);
        }
        settings.Settings = componentSettings;
        return componentSettings;
    }
}
