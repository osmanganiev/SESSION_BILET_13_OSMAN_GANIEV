namespace ClassLibrary1;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Linq;


// ИНТЕРФЕЙСЫ


/// <summary>
/// Интерфейс источника конфигурации (Strategy Pattern)
/// </summary>
public interface IConfigurationSource
{
    Dictionary<string, string> Load();
    void Save(Dictionary<string, string> configuration);
    string GetSourceName();
}

/// <summary>
/// Интерфейс наблюдателя за изменениями конфигурации (Observer Pattern)
/// </summary>
public interface IConfigurationObserver
{
    void OnConfigurationChanged(string key, string oldValue, string newValue);
}

/// <summary>
/// Интерфейс для аудита изменений
/// </summary>
public interface IAuditLogger
{
    void LogChange(string key, string oldValue, string newValue, DateTime timestamp);
    void LogInitialization(DateTime timestamp, string source);
    List<string> GetAuditLog();
}


// РЕАЛИЗАЦИЯ ИСТОЧНИКОВ КОНФИГУРАЦИИ (Strategy Pattern)


/// <summary>
/// Источник конфигурации из файла
/// </summary>
public class FileConfigurationSource : IConfigurationSource
{
    private readonly string _filePath;

    public FileConfigurationSource(string filePath)
    {
        _filePath = filePath;
    }

    public Dictionary<string, string> Load()
    {
        Console.WriteLine($"[FileConfigurationSource] Загрузка конфигурации из файла: {_filePath}");
        
        // Симуляция загрузки из файла
        return new Dictionary<string, string>
        {
            { "AppName", "ConfigurationManager" },
            { "Version", "1.0.0" },
            { "MaxConnections", "100" },
            { "Timeout", "30" }
        };
    }

    public void Save(Dictionary<string, string> configuration)
    {
        Console.WriteLine($"[FileConfigurationSource] Сохранение конфигурации в файл: {_filePath}");
        // Симуляция сохранения в файл
    }

    public string GetSourceName() => "File Configuration";
}

/// <summary>
/// Источник конфигурации из переменных окружения
/// </summary>
public class EnvironmentConfigurationSource : IConfigurationSource
{
    public Dictionary<string, string> Load()
    {
        Console.WriteLine("[EnvironmentConfigurationSource] Загрузка конфигурации из переменных окружения");
        
        return new Dictionary<string, string>
        {
            { "Environment", "Production" },
            { "LogLevel", "Info" },
            { "EnableDebug", "false" }
        };
    }

    public void Save(Dictionary<string, string> configuration)
    {
        Console.WriteLine("[EnvironmentConfigurationSource] Сохранение в переменные окружения");
        // Переменные окружения обычно не сохраняются обратно
    }

    public string GetSourceName() => "Environment Variables";
}

/// <summary>
/// Источник конфигурации из базы данных
/// </summary>
public class DatabaseConfigurationSource : IConfigurationSource
{
    private readonly string _connectionString;

    public DatabaseConfigurationSource(string connectionString)
    {
        _connectionString = connectionString;
    }

    public Dictionary<string, string> Load()
    {
        Console.WriteLine($"[DatabaseConfigurationSource] Загрузка конфигурации из БД: {_connectionString}");
        
        return new Dictionary<string, string>
        {
            { "DatabaseHost", "localhost" },
            { "DatabasePort", "5432" },
            { "CacheEnabled", "true" }
        };
    }

    public void Save(Dictionary<string, string> configuration)
    {
        Console.WriteLine($"[DatabaseConfigurationSource] Сохранение конфигурации в БД: {_connectionString}");
        // Симуляция сохранения в БД
    }

    public string GetSourceName() => "Database Configuration";
}


// АУДИТ ЛОГГЕР


/// <summary>
/// Реализация аудита изменений конфигурации
/// </summary>
public class AuditLogger : IAuditLogger
{
    private readonly List<string> _auditLog = new List<string>();
    private readonly object _lockObject = new object();

    public void LogChange(string key, string oldValue, string newValue, DateTime timestamp)
    {
        lock (_lockObject)
        {
            string logEntry = $"[{timestamp:yyyy-MM-dd HH:mm:ss}] CHANGE: Key='{key}', OldValue='{oldValue}', NewValue='{newValue}'";
            _auditLog.Add(logEntry);
            Console.WriteLine($"[AUDIT] {logEntry}");
        }
    }

    public void LogInitialization(DateTime timestamp, string source)
    {
        lock (_lockObject)
        {
            string logEntry = $"[{timestamp:yyyy-MM-dd HH:mm:ss}] INIT: Configuration initialized from '{source}'";
            _auditLog.Add(logEntry);
            Console.WriteLine($"[AUDIT] {logEntry}");
        }
    }

    public List<string> GetAuditLog()
    {
        lock (_lockObject)
        {
            return new List<string>(_auditLog);
        }
    }
}


// SINGLETON - ГЛАВНЫЙ КОМПОНЕНТ УПРАВЛЕНИЯ КОНФИГУРАЦИЕЙ


/// <summary>
/// Конфигурационный менеджер (Singleton Pattern)
/// Обеспечивает централизованное управление конфигурацией приложения
/// </summary>
public sealed class ConfigurationManager
{
    // Статическое поле для хранения единственного экземпляра
    private static ConfigurationManager? _instance;
    
    // Объект для синхронизации потоков (thread-safety)
    private static readonly object _lock = new object();
    
    // Блокировка для потокобезопасного доступа к конфигурации
    private readonly ReaderWriterLockSlim _configLock = new ReaderWriterLockSlim();
    
    // Хранилище конфигурационных параметров
    private Dictionary<string, string> _configuration;
    
    // Источник конфигурации
    private IConfigurationSource? _configurationSource;
    
    // Флаг инициализации
    private bool _isInitialized = false;
    
    // Список наблюдателей (Observer Pattern)
    private readonly List<IConfigurationObserver> _observers = new List<IConfigurationObserver>();
    
    // Аудит логгер
    private readonly IAuditLogger _auditLogger;

    /// <summary>
    /// Приватный конструктор предотвращает создание экземпляров извне
    /// </summary>
    private ConfigurationManager()
    {
        _configuration = new Dictionary<string, string>();
        _auditLogger = new AuditLogger();
        Console.WriteLine("[ConfigurationManager] Экземпляр создан");
    }

    /// <summary>
    /// Получение единственного экземпляра (Thread-Safe Singleton)
    /// </summary>
    public static ConfigurationManager Instance
    {
        get
        {
            if (_instance == null)
            {
                lock (_lock)
                {
                    if (_instance == null)
                    {
                        _instance = new ConfigurationManager();
                    }
                }
            }
            return _instance;
        }
    }

    /// <summary>
    /// Инициализация конфигурационного контекста
    /// </summary>
    public void Initialize(IConfigurationSource source)
    {
        lock (_lock)
        {
            if (_isInitialized)
            {
                Console.WriteLine("[ConfigurationManager] Конфигурация уже инициализирована. Пропуск повторной инициализации.");
                return;
            }

            Console.WriteLine("[ConfigurationManager] Инициализация конфигурации...");
            
            _configurationSource = source ?? throw new ArgumentNullException(nameof(source));
            
            _configLock.EnterWriteLock();
            try
            {
                _configuration = _configurationSource.Load();
                _isInitialized = true;
                _auditLogger.LogInitialization(DateTime.Now, _configurationSource.GetSourceName());
                
                Console.WriteLine($"[ConfigurationManager] Инициализация завершена. Загружено {_configuration.Count} параметров.");
            }
            finally
            {
                _configLock.ExitWriteLock();
            }
        }
    }

    /// <summary>
    /// Получение значения параметра конфигурации по ключу
    /// </summary>
    public string? GetValue(string key)
    {
        EnsureInitialized();

        _configLock.EnterReadLock();
        try
        {
            if (_configuration.TryGetValue(key, out string? value))
            {
                Console.WriteLine($"[ConfigurationManager] GetValue('{key}') = '{value}'");
                return value;
            }
            
            Console.WriteLine($"[ConfigurationManager] GetValue('{key}') - ключ не найден");
            return null;
        }
        finally
        {
            _configLock.ExitReadLock();
        }
    }

    /// <summary>
    /// Изменение значения параметра конфигурации с валидацией
    /// </summary>
    public void SetValue(string key, string value)
    {
        EnsureInitialized();

        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Ключ не может быть пустым", nameof(key));
        }

        _configLock.EnterWriteLock();
        try
        {
            string? oldValue = _configuration.ContainsKey(key) ? _configuration[key] : null;
            
            // Валидация (можно расширить)
            if (!ValidateValue(key, value))
            {
                throw new InvalidOperationException($"Значение '{value}' не прошло валидацию для ключа '{key}'");
            }

            _configuration[key] = value;
            
            Console.WriteLine($"[ConfigurationManager] SetValue('{key}', '{value}')");
            
            // Логирование изменения
            _auditLogger.LogChange(key, oldValue ?? "null", value, DateTime.Now);
            
            // Уведомление наблюдателей
            NotifyObservers(key, oldValue, value);
        }
        finally
        {
            _configLock.ExitWriteLock();
        }
    }

    /// <summary>
    /// Сохранение текущего состояния конфигурации
    /// </summary>
    public void Persist()
    {
        EnsureInitialized();

        if (_configurationSource == null)
        {
            throw new InvalidOperationException("Источник конфигурации не установлен");
        }

        _configLock.EnterReadLock();
        try
        {
            Console.WriteLine("[ConfigurationManager] Сохранение конфигурации...");
            _configurationSource.Save(new Dictionary<string, string>(_configuration));
            Console.WriteLine("[ConfigurationManager] Конфигурация успешно сохранена");
        }
        finally
        {
            _configLock.ExitReadLock();
        }
    }

    /// <summary>
    /// Добавление наблюдателя (Observer Pattern)
    /// </summary>
    public void AddObserver(IConfigurationObserver observer)
    {
        lock (_observers)
        {
            if (!_observers.Contains(observer))
            {
                _observers.Add(observer);
                Console.WriteLine($"[ConfigurationManager] Наблюдатель добавлен: {observer.GetType().Name}");
            }
        }
    }

    /// <summary>
    /// Удаление наблюдателя
    /// </summary>
    public void RemoveObserver(IConfigurationObserver observer)
    {
        lock (_observers)
        {
            _observers.Remove(observer);
            Console.WriteLine($"[ConfigurationManager] Наблюдатель удален: {observer.GetType().Name}");
        }
    }

    /// <summary>
    /// Получение всех параметров конфигурации
    /// </summary>
    public Dictionary<string, string> GetAllSettings()
    {
        EnsureInitialized();

        _configLock.EnterReadLock();
        try
        {
            return new Dictionary<string, string>(_configuration);
        }
        finally
        {
            _configLock.ExitReadLock();
        }
    }

    /// <summary>
    /// Получение аудит лога
    /// </summary>
    public List<string> GetAuditLog()
    {
        return _auditLogger.GetAuditLog();
    }

    /// <summary>
    /// Проверка инициализации
    /// </summary>
    private void EnsureInitialized()
    {
        if (!_isInitialized)
        {
            throw new InvalidOperationException("ConfigurationManager не инициализирован. Вызовите Initialize() перед использованием.");
        }
    }

    /// <summary>
    /// Валидация значения (можно расширить правилами)
    /// </summary>
    private bool ValidateValue(string key, string value)
    {
        // Простая валидация - можно расширить
        if (value == null) return false;
        
        // Специальные правила для определенных ключей
        if (key == "MaxConnections" || key == "Timeout")
        {
            return int.TryParse(value, out int intValue) && intValue > 0;
        }

        return true;
    }

    /// <summary>
    /// Уведомление наблюдателей об изменениях
    /// </summary>
    private void NotifyObservers(string key, string? oldValue, string newValue)
    {
        lock (_observers)
        {
            foreach (var observer in _observers)
            {
                try
                {
                    observer.OnConfigurationChanged(key, oldValue ?? "null", newValue);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[ConfigurationManager] Ошибка при уведомлении наблюдателя: {ex.Message}");
                }
            }
        }
    }
}


// ПРИМЕРЫ НАБЛЮДАТЕЛЕЙ


/// <summary>
/// Компонент базы данных, который реагирует на изменения конфигурации
/// </summary>
public class DatabaseComponent : IConfigurationObserver
{
    private readonly string _componentName;

    public DatabaseComponent(string componentName)
    {
        _componentName = componentName;
    }

    public void OnConfigurationChanged(string key, string oldValue, string newValue)
    {
        Console.WriteLine($"[{_componentName}] Получено уведомление: '{key}' изменен с '{oldValue}' на '{newValue}'");
        
        // Обработка изменений специфичных параметров
        if (key == "DatabaseHost" || key == "DatabasePort")
        {
            Console.WriteLine($"[{_componentName}] Переподключение к базе данных с новыми параметрами...");
        }
    }
}

/// <summary>
/// Компонент логирования
/// </summary>
public class LoggingComponent : IConfigurationObserver
{
    public void OnConfigurationChanged(string key, string oldValue, string newValue)
    {
        if (key == "LogLevel")
        {
            Console.WriteLine($"[LoggingComponent] Уровень логирования изменен на: {newValue}");
        }
    }
}

// ДЕМОНСТРАЦИОННАЯ ПРОГРАММА


public class Program
{
    public static void Main(string[] args)
    {
        Console.WriteLine("=== ПОДСИСТЕМА УПРАВЛЕНИЯ КОНФИГУРАЦИЕЙ ===\n");

        try
        {
            // 1. Получение экземпляра Singleton
            Console.WriteLine("--- Шаг 1: Получение экземпляра ConfigurationManager ---");
            var configManager = ConfigurationManager.Instance;
            var configManager2 = ConfigurationManager.Instance;
            
            Console.WriteLine($"Один и тот же экземпляр? {ReferenceEquals(configManager, configManager2)}");
            Console.WriteLine();

            // 2. Инициализация с источником конфигурации
            Console.WriteLine("--- Шаг 2: Инициализация конфигурации ---");
            var fileSource = new FileConfigurationSource("app.config");
            configManager.Initialize(fileSource);
            
            // Попытка повторной инициализации (будет проигнорирована)
            configManager.Initialize(fileSource);
            Console.WriteLine();

            // 3. Добавление наблюдателей
            Console.WriteLine("--- Шаг 3: Регистрация наблюдателей ---");
            var dbComponent = new DatabaseComponent("DatabaseComponent");
            var loggingComponent = new LoggingComponent();
            
            configManager.AddObserver(dbComponent);
            configManager.AddObserver(loggingComponent);
            Console.WriteLine();

            // 4. Чтение конфигурации
            Console.WriteLine("--- Шаг 4: Чтение параметров конфигурации ---");
            string? appName = configManager.GetValue("AppName");
            string? version = configManager.GetValue("Version");
            string? maxConn = configManager.GetValue("MaxConnections");
            Console.WriteLine();

            // 5. Отображение всех настроек
            Console.WriteLine("--- Шаг 5: Все параметры конфигурации ---");
            var allSettings = configManager.GetAllSettings();
            foreach (var setting in allSettings)
            {
                Console.WriteLine($"  {setting.Key} = {setting.Value}");
            }
            Console.WriteLine();

            // 6. Изменение параметров (с уведомлением наблюдателей)
            Console.WriteLine("--- Шаг 6: Изменение параметров конфигурации ---");
            configManager.SetValue("MaxConnections", "200");
            configManager.SetValue("LogLevel", "Debug");
            configManager.SetValue("DatabaseHost", "192.168.1.100");
            Console.WriteLine();

            // 7. Попытка установить невалидное значение
            Console.WriteLine("--- Шаг 7: Валидация данных ---");
            try
            {
                configManager.SetValue("MaxConnections", "invalid");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка валидации: {ex.Message}");
            }
            Console.WriteLine();

            // 8. Сохранение конфигурации
            Console.WriteLine("--- Шаг 8: Сохранение конфигурации ---");
            configManager.Persist();
            Console.WriteLine();

            // 9. Демонстрация работы с разными источниками
            Console.WriteLine("--- Шаг 9: Загрузка из других источников ---");
            
            // Создание нового менеджера для демонстрации (в реальности нельзя из-за Singleton)
            // Здесь просто показываем возможные источники
            var envSource = new EnvironmentConfigurationSource();
            var dbSource = new DatabaseConfigurationSource("Server=localhost;Database=config");
            
            Console.WriteLine($"Доступные источники:");
            Console.WriteLine($"  - {fileSource.GetSourceName()}");
            Console.WriteLine($"  - {envSource.GetSourceName()}");
            Console.WriteLine($"  - {dbSource.GetSourceName()}");
            Console.WriteLine();

            // 10. Отображение аудит лога
            Console.WriteLine("--- Шаг 10: Аудит изменений ---");
            var auditLog = configManager.GetAuditLog();
            foreach (var logEntry in auditLog)
            {
                Console.WriteLine($"  {logEntry}");
            }
            Console.WriteLine();

            // 11. Демонстрация потокобезопасности
            Console.WriteLine("--- Шаг 11: Демонстрация потокобезопасности ---");
            Thread thread1 = new Thread(() =>
            {
                for (int i = 0; i < 3; i++)
                {
                    configManager.SetValue("ThreadTest", $"Thread1-{i}");
                    Thread.Sleep(100);
                }
            });

            Thread thread2 = new Thread(() =>
            {
                for (int i = 0; i < 3; i++)
                {
                    string? value = configManager.GetValue("ThreadTest");
                    Thread.Sleep(100);
                }
            });

            thread1.Start();
            thread2.Start();
            thread1.Join();
            thread2.Join();

            Console.WriteLine("\n=== ЗАВЕРШЕНИЕ РАБОТЫ ===");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ОШИБКА: {ex.Message}");
            Console.WriteLine($"StackTrace: {ex.StackTrace}");
        }
    }
}
