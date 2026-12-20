using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using DataBaseGenerator.UI.Wpf.Service;
using NLog;

namespace DataBaseGenerator.UI.Wpf.ViewModel.Options
{
    public sealed class GenerationOptionsStore
    {
        private static readonly ILogger Logger = LogManager.GetCurrentClassLogger();
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly string _path;
        private bool _loading;

        public GenerationOptionsStore()
        {
            _path = Path.Combine(UserDataPaths.SettingsDirectory, "generation-options.json");

            var document = Read();
            MySql = Create("BirthdateMySql", document?.MySql);
        }

        public PatientGenerationOptions MySql { get; }

        private PatientGenerationOptions Create(string groupName, GenerationOptionsData data)
        {
            var options = new PatientGenerationOptions(groupName);
            if (data != null)
            {
                _loading = true;
                options.CopyFrom(data);
                _loading = false;
            }

            options.PropertyChanged += (_, _) => Save();
            return options;
        }

        private GenerationOptionsDocument Read()
        {
            if (!File.Exists(_path))
                return new GenerationOptionsDocument();

            try
            {
                return JsonSerializer.Deserialize<GenerationOptionsDocument>(File.ReadAllText(_path), JsonOptions);
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "Не удалось прочитать {0}", _path);
                return null;
            }
        }

        private void Save()
        {
            if (_loading)
                return;

            try
            {
                var document = new GenerationOptionsDocument
                {
                    MySql = MySql.ToData()
                };

                File.WriteAllText(_path, JsonSerializer.Serialize(document, JsonOptions));
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "Не удалось сохранить {0}", _path);
            }
        }

        private sealed class GenerationOptionsDocument
        {
            public GenerationOptionsData MySql { get; set; }
        }
    }
}
