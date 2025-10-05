# Windows Setup Tool

Автоматизированный инструмент для настройки чистой установки Windows с современным интерфейсом в стиле Proxmox.

## 🎯 Особенности

- **Модульная архитектура** - слоистая структура с четким разделением ответственности
- **JSON конфигурация** - полностью настраиваемая через config.json
- **Интерактивный выбор задач** - удобный интерфейс с чекбоксами для выбора задач перед запуском
- **Proxmox-стиль UI** - темная тема, консольный вывод в реальном времени
- **Гибкое выполнение** - запустите все задачи или выберите только нужные
- **Прогресс и статистика** - детальное отображение выполнения задач
- **Поддержка зависимостей** - задачи выполняются в правильном порядке
- **Обработка ошибок** - продолжение выполнения даже при ошибках

## 🏗️ Архитектура

```
WInSetupTool/
├── Core/                          # Базовый слой
│   ├── Interfaces/                # Интерфейсы
│   │   └── ITask.cs              # Интерфейс задачи
│   └── Utilities/                 # Утилиты
│       ├── PowerShellExecutor.cs  # Выполнение PowerShell
│       ├── RegistryManager.cs     # Работа с реестром
│       ├── FileSystemManager.cs   # Файловые операции
│       └── ProcessRunner.cs       # Запуск процессов
│
├── Tasks/                         # Слой задач
│   ├── BaseTask.cs               # Базовая задача
│   ├── Registry/                  # Задачи реестра
│   │   └── SetRegistryValueTask.cs
│   ├── PowerShell/                # PowerShell задачи
│   │   └── RunPowerShellScriptTask.cs
│   └── Installation/              # Установка ПО
│       ├── InstallProgramTask.cs
│       └── InstallChocolateyPackageTask.cs
│
├── Actions/                       # Слой действий (категории)
│   └── ActionGroup.cs            # Группа действий
│
├── Pipeline/                      # Оркестратор
│   ├── SetupPipeline.cs          # Пайплайн выполнения
│   └── ConfigurationLoader.cs     # Загрузчик конфигурации
│
├── Models/                        # Модели данных
│   └── SetupConfiguration.cs      # Конфигурация
│
├── ViewModels/                    # MVVM ViewModel
│   └── MainViewModel.cs          # Главная ViewModel
│
├── Views/                         # Представления
│   └── MainWindow.xaml           # Главное окно
│
└── Config/                        # Конфигурация
    └── config.json               # Файл настроек
```

## 🚀 Быстрый старт

### Подготовка

1. Скопируйте всю папку проекта на C: диск после установки Windows
2. Поместите установщики программ в папку `Installers/`
3. Положите установщик .NET 8 SDK: `Installers/dotnet-sdk-8.0-win-x64.exe`

### Структура для развертывания

```
C:\WindowsSetup\
├── bootstrap.cmd              # Запускаем это
├── Installers/                # Установщики программ
│   ├── dotnet-sdk-8.0-win-x64.exe
│   ├── AdobeReaderDC.exe
│   └── ...другие установщики
└── WInSetupTool/             # Весь проект
    ├── Config/config.json
    └── ...все файлы проекта
```

### Запуск

1. **Правой кнопкой** на `bootstrap.cmd` → **Запуск от имени администратора**
2. Скрипт автоматически:
   - Установит .NET 8 SDK (если не установлен)
   - Скомпилирует приложение
   - Запустит Windows Setup Tool
3. Нажмите **Start Setup** в главном окне
4. Откроется окно **выбора задач** с чекбоксами:
   - Выберите группы действий и конкретные задачи
   - Используйте кнопки **Select All** / **Deselect All** для быстрого выбора
   - Нажмите **Start Setup** для начала выполнения
5. Наблюдайте за прогрессом в консольном выводе главного окна

## ⚙️ Конфигурация

Вся настройка производится через `Config/config.json`:

### Структура конфигурации

```json
{
  "version": "1.0",
  "name": "Complete Windows Setup",
  "description": "Описание конфигурации",
  "settings": {
    "auto_start": false,              // Автоматический запуск
    "continue_on_error": true,        // Продолжать при ошибках
    "installer_base_path": ".\\Installers",
    "log_path": ".\\Logs"
  },
  "action_groups": [...]              // Группы действий
}
```

### Группы действий (Action Groups)

Каждая группа объединяет связанные задачи:

```json
{
  "id": "system_preparation",
  "name": "System Preparation",
  "description": "Prepare system for setup",
  "enabled": true,
  "order": 1,                        // Порядок выполнения
  "tasks": [...]                     // Список задач
}
```

### Типы задач

#### 1. Registry Set - Изменение реестра

```json
{
  "type": "registry_set",
  "name": "Show File Extensions",
  "enabled": true,
  "parameters": {
    "key_path": "HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced",
    "value_name": "HideFileExt",
    "value": 0,
    "value_kind": "DWord"           // String, DWord, QWord, Binary, MultiString
  }
}
```

#### 2. PowerShell - Выполнение скриптов

```json
{
  "type": "powershell",
  "id": "install_chocolatey",
  "name": "Install Chocolatey",
  "enabled": true,
  "parameters": {
    "script": "Set-ExecutionPolicy Bypass -Scope Process -Force; iex ((New-Object System.Net.WebClient).DownloadString('https://community.chocolatey.org/install.ps1'))",
    "requires_admin": true
  }
}
```

#### 3. Install Program - Установка из файла

```json
{
  "type": "install_program",
  "enabled": true,
  "parameters": {
    "name": "Adobe Reader",
    "installer": "AdobeReaderDC.exe",    // Относительно installer_base_path
    "args": "/sAll /msi /norestart /quiet",
    "timeout": 300000                     // Таймаут в миллисекундах
  }
}
```

#### 4. Install Chocolatey Package - Установка через Chocolatey

```json
{
  "type": "install_chocolatey_package",
  "enabled": true,
  "parameters": {
    "package": "googlechrome",
    "version": "120.0.0"                  // Опционально
  }
}
```

## 🎨 Интерфейс

Интерфейс выполнен в стиле Proxmox:

- **Темная тема** - приятная для глаз цветовая схема
- **Консольный вывод** - в реальном времени с подсветкой уровней (INFO, SUCCESS, ERROR, WARN)
- **Прогресс-бар** - отображение общего прогресса
- **Статистика** - количество выполненных/проваленных задач
- **Цветовая кодировка**:
  - 🟠 Оранжевый - основной цвет (Proxmox)
  - 🟢 Зеленый - успех
  - 🔴 Красный - ошибка
  - 🟡 Желтый - предупреждение
  - 🔵 Синий - информация

## 📝 Примеры использования

### Пример 1: Базовая настройка системы

```json
{
  "action_groups": [
    {
      "id": "basic_tweaks",
      "name": "Basic System Tweaks",
      "enabled": true,
      "order": 1,
      "tasks": [
        {
          "type": "registry_set",
          "name": "Show file extensions",
          "enabled": true,
          "parameters": {
            "key_path": "HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced",
            "value_name": "HideFileExt",
            "value": 0,
            "value_kind": "DWord"
          }
        },
        {
          "type": "powershell",
          "id": "disable_sleep",
          "name": "Disable Sleep",
          "enabled": true,
          "parameters": {
            "script": "powercfg /change standby-timeout-ac 0",
            "requires_admin": true
          }
        }
      ]
    }
  ]
}
```

### Пример 2: Установка ПО разработчика

```json
{
  "action_groups": [
    {
      "id": "dev_tools",
      "name": "Development Tools",
      "enabled": true,
      "order": 1,
      "tasks": [
        {
          "type": "install_chocolatey_package",
          "parameters": { "package": "git" }
        },
        {
          "type": "install_chocolatey_package",
          "parameters": { "package": "vscode" }
        },
        {
          "type": "install_chocolatey_package",
          "parameters": { "package": "nodejs-lts" }
        },
        {
          "type": "install_chocolatey_package",
          "parameters": { "package": "dotnet-sdk" }
        }
      ]
    }
  ]
}
```

## 🔧 Расширение функциональности

### Создание новой задачи

1. Создайте класс, наследующий `BaseTask`:

```csharp
public class MyCustomTask : BaseTask
{
    public override string Id => "my_custom_task";
    public override string Name => "My Custom Task";
    public override string Description => "Does something custom";
    public override string Category => "Custom";

    protected override async Task<TaskResult> ExecuteInternalAsync(
        IProgress<TaskProgress>? progress,
        CancellationToken cancellationToken)
    {
        var result = new TaskResult();

        // Ваша логика здесь
        ReportProgress(progress, TaskStatus.Running, 50, "Doing work...");

        result.Success = true;
        result.Message = "Task completed";
        return result;
    }
}
```

2. Добавьте поддержку в `ConfigurationLoader.cs`:

```csharp
return taskConfig.Type.ToLower() switch
{
    "registry_set" => CreateRegistrySetTask(taskConfig, parameters),
    "my_custom" => CreateMyCustomTask(taskConfig, parameters), // Добавьте это
    _ => null
};
```

## 🛠️ Разработка

### Требования

- .NET 8.0 SDK
- Visual Studio 2022 или VS Code
- Windows 10/11

### Сборка проекта

```bash
# Клонируйте репозиторий
cd WInSetupTool

# Восстановите зависимости
dotnet restore

# Соберите проект
dotnet build -c Release

# Запустите
dotnet run
```

### Отладка

1. Откройте `WInSetupTool.sln` в Visual Studio
2. Установите точки останова
3. F5 для запуска с отладкой

## 📦 Развертывание

### Создание релиза

```bash
# Публикация self-contained приложения
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

Результат будет в `bin\Release\net8.0-windows\win-x64\publish\`

## ⚠️ Важные замечания

1. **Права администратора** - обязательны для большинства операций
2. **Резервное копирование** - рекомендуется создать точку восстановления перед запуском
3. **Тестирование** - проверьте конфигурацию на виртуальной машине перед использованием на production системе
4. **Антивирус** - может блокировать некоторые операции, добавьте в исключения
5. **UAC** - временно отключается во время выполнения и восстанавливается в конце

## 🤝 Вклад в проект

Приветствуются pull requests! Для серьезных изменений сначала создайте issue.

## 📄 Лицензия

MIT License - используйте свободно

## 🔗 Полезные ссылки

- [Chocolatey Packages](https://community.chocolatey.org/packages)
- [PowerShell Documentation](https://docs.microsoft.com/powershell/)
- [Windows Registry Reference](https://docs.microsoft.com/windows/win32/sysinfo/registry)

## 📞 Поддержка

При возникновении проблем создайте issue в репозитории проекта.

---

**Автор**: Создано с помощью Claude Code
**Версия**: 1.0.0
