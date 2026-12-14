using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using DataBaseGenerator.Core.LiteDbGenerator.Enums;
using DataBaseGenerator.Core.LiteDbGenerator.Models;
using FellowOakDicom;
using LiteDB;

namespace DataBaseGenerator.UI.Wpf.DicomFileParser
{
    public class DicomParser
    {
        public DicomFileInfo ParseFile(string filePath)
        {
            try
            {
                return ParseDataset(DicomFile.Open(filePath).Dataset);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error parsing {filePath}: {ex.Message}");
                return null;
            }
        }

        public DicomFileInfo ParseDataset(DicomDataset dataset)
        {
            try
            {
                var name = ParseDicomName(dataset.GetStringValue(DicomTag.PatientName, string.Empty));
                var birthDate = dataset.GetDateTimeValue(DicomTag.PatientBirthDate);

                var patient = new PatientLiteDb()
                {
                    Id = null,
                    PatientID = dataset.GetStringValue(DicomTag.PatientID),
                    LastName = name.lastName,
                    FirstName = name.firstName,
                    MiddleName = name.middleName,
                    BirthDate = birthDate,
                    Sex = ParsePatientSex(dataset.GetStringValue(DicomTag.PatientSex, string.Empty)),
                    Phone = dataset.GetStringValue(DicomTag.PatientTelephoneNumbers, string.Empty),
                    Address = dataset.GetStringValue(DicomTag.PatientAddress, string.Empty),
                    Comments = dataset.GetStringValue(DicomTag.PatientComments, string.Empty),
                    Occupation = dataset.GetStringValue(DicomTag.Occupation, string.Empty),
                    Age = GetPatientAge(dataset, birthDate)
                };

                patient.FullName = $"{patient.LastName} {patient.FirstName} {patient.MiddleName}".Trim();

                var study = new StudyLiteDb()
                {
                    Id = ObjectId.NewObjectId(),
                    StudyInstanceUid = dataset.GetStringValue(DicomTag.StudyInstanceUID, string.Empty),
                    StudyId = dataset.GetStringValue(DicomTag.StudyID, string.Empty),
                    SnapshotLastName = patient.LastName,
                    SnapshotFirstName = patient.FirstName,
                    SnapshotPatronymic = patient.MiddleName,
                    SnapshotPatientId = patient.PatientID,
                    SnapshotPatientSex = patient.Sex,
                    PatientBirthDate = patient.BirthDate,
                    AccessionNumber = dataset.GetStringValue(DicomTag.AccessionNumber, string.Empty),
                    BodyParts = GetBodyParts(dataset),
                    StudyDateTime = GetStudyDateTime(dataset) ?? default,
                    EffectiveDosemSv = GetEffectiveDosemSv(dataset),
                    Status = string.Empty
                };

                var series = new SeriesLiteDb()
                {
                    Id = ObjectId.NewObjectId(),
                    SeriesInstanceUid = dataset.GetStringValue(DicomTag.SeriesInstanceUID, string.Empty),
                    StudyInstanceUid = study.StudyInstanceUid,
                    OperatorName = dataset.GetStringValue(DicomTag.OperatorsName, string.Empty),
                    Modality = dataset.GetStringValue(DicomTag.Modality, string.Empty),
                    BodyPartExamined = GetBodyPartExamined(dataset),
                    SeriesDateTime = GetSeriesDateTime(dataset) ?? study.StudyDateTime
                };

                var image = new ImageLiteDb()
                {
                    Id = ObjectId.NewObjectId(),
                    SopInstanceUid = dataset.GetStringValue(DicomTag.SOPInstanceUID, string.Empty),
                    SeriesInstanceUid = series.SeriesInstanceUid,
                    StudyInstanceUid = study.StudyInstanceUid,
                    BodyPart = GetBodyPartExamined(dataset),
                    Projection = GetProjection(dataset),
                    Laterality = GetLaterality(dataset),
                    InstanceDose = GetDose(dataset),
                    EffectiveDosemSv = study.EffectiveDosemSv,
                    AcquisitionTime = GetAcquisitionTime(dataset, series.SeriesDateTime) ?? series.SeriesDateTime
                };

                return new DicomFileInfo
                {
                    Patient = patient,
                    Study = study,
                    Series = series,
                    Image = image
                };
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
                return null;
            }
        }


        private (string lastName, string firstName, string middleName) ParseDicomName(string dicomName)
        {
            if (string.IsNullOrWhiteSpace(dicomName))
                return (string.Empty, string.Empty, string.Empty);
            
            var parts = dicomName.Split('=')[0].Split('^');
            return (
                lastName: parts.Length > 0 ? parts[0].Trim() : string.Empty,
                firstName: parts.Length > 1 ? parts[1].Trim() : string.Empty,
                middleName: parts.Length > 2 ? parts[2].Trim() : string.Empty
            );
        }

        private PatientSex ParsePatientSex(string sex)
        {
            if (string.IsNullOrWhiteSpace(sex))
                return PatientSex.Other;

            return sex.ToUpper() switch
            {
                "M" => PatientSex.Male,
                "F" => PatientSex.Female,
                "O" => PatientSex.Other,
                _ => PatientSex.Other
            };
        }

        private string GetPatientAge(DicomDataset dataset, DateTime? birthDate)
        {
            var age = dataset.GetStringValue(DicomTag.PatientAge, string.Empty)?.Trim();
            return !string.IsNullOrWhiteSpace(age)
                ? age
                : CalculateAge(birthDate);
        }

        private string CalculateAge(DateTime? birthDate)
        {
            if (!birthDate.HasValue)
                return string.Empty;

            var today = DateTime.Today;
            var age = today.Year - birthDate.Value.Year;

            if (birthDate.Value.Date > today.AddYears(-age))
                age--;

            return $"{age:000}Y";
        }

        private static string GetProjection(DicomDataset dataset)
        {
            var projection = string.Empty;

            if (dataset.Contains(DicomTag.ViewCodeSequence))
            {
                var item = dataset.GetSequence(DicomTag.ViewCodeSequence).Items.FirstOrDefault();
                if (item != null)
                    projection = item.GetStringValue(DicomTag.CodeMeaning, string.Empty);
            }

            return !string.IsNullOrWhiteSpace(projection)
                ? projection
                : dataset.GetStringValue(DicomTag.ViewPosition, string.Empty);
        }

        private static string GetBodyPartExamined(DicomDataset dataset)
        {
            var bodyPart = dataset.GetStringValue(DicomTag.BodyPartExamined, string.Empty);
            if (!string.IsNullOrWhiteSpace(bodyPart))
                return bodyPart;

            if (!dataset.Contains(DicomTag.AnatomicRegionSequence))
                return string.Empty;

            var item = dataset.GetSequence(DicomTag.AnatomicRegionSequence).Items.FirstOrDefault();
            return item == null
                ? string.Empty
                : item.GetStringValue(DicomTag.CodeMeaning, string.Empty);
        }

        private static string GetLaterality(DicomDataset dataset)
        {
            var laterality = dataset.GetStringValue(DicomTag.ImageLaterality, string.Empty);
            return string.IsNullOrWhiteSpace(laterality)
                ? dataset.GetStringValue(DicomTag.Laterality, string.Empty)
                : laterality;
        }

        private static double GetDose(DicomDataset dataset)
        {
            return dataset.GetDoubleValue(DicomTag.EntranceDoseInmGy)
                ?? dataset.GetDoubleValue(DicomTag.EntranceDose)
                ?? 0;
        }

        private static readonly DicomTag EffectiveDoseTag = new(0x0031, 0x0201);

        private static double GetEffectiveDosemSv(DicomDataset dataset)
        {
            if (dataset.TryGetSingleValue(EffectiveDoseTag, out double microSv) && microSv >= 0)
                return microSv / 1000;

            if (dataset.TryGetString(EffectiveDoseTag, out var raw) &&
                double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) &&
                parsed >= 0)
            {
                return parsed / 1000;
            }

            return 0;
        }

        private string[] GetBodyParts(DicomDataset dataset)
        {
            var bodyPart = GetBodyPartExamined(dataset);
            return string.IsNullOrWhiteSpace(bodyPart)
                ? Array.Empty<string>()
                : new[] { bodyPart };
        }

        private DateTime? GetStudyDateTime(DicomDataset dataset)
        {
            return CombineDicomDateTime(
                dataset.GetStringValue(DicomTag.StudyDate, string.Empty),
                dataset.GetStringValue(DicomTag.StudyTime, string.Empty));
        }

        private DateTime? GetSeriesDateTime(DicomDataset dataset)
        {
            var date = dataset.GetStringValue(DicomTag.SeriesDate, string.Empty);
            if (string.IsNullOrWhiteSpace(date))
                date = dataset.GetStringValue(DicomTag.StudyDate, string.Empty);

            var time = dataset.GetStringValue(DicomTag.SeriesTime, string.Empty);
            if (string.IsNullOrWhiteSpace(time))
                time = dataset.GetStringValue(DicomTag.StudyTime, string.Empty);

            return CombineDicomDateTime(date, time);
        }

        private static DateTime? CombineDicomDateTime(string dateStr, string timeStr)
        {
            if (string.IsNullOrWhiteSpace(dateStr))
                return null;

            if (!DateTime.TryParseExact(dateStr.Trim(), "yyyyMMdd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                return null;

            if (string.IsNullOrWhiteSpace(timeStr))
                return date.Date;
           
            return TryParseDicomTime(timeStr, out var time)
                ? date.Date.Add(time)
                : date.Date;
        }

        private DateTime? GetAcquisitionTime(DicomDataset dataset, DateTime fallbackDateTime)
        {
            var dateTimeStr = dataset.GetStringValue(DicomTag.AcquisitionDateTime)?.Trim();
            if (!string.IsNullOrWhiteSpace(dateTimeStr))
            {
                var value = new string(dateTimeStr.TakeWhile(c => char.IsDigit(c) || c == '.').ToArray());

                if (value.Length >= 8 &&
                    DateTime.TryParseExact(value[..8], "yyyyMMdd",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateTimeDate))
                {
                    if (value.Length == 8)
                        return dateTimeDate;

                    if (TryParseDicomTime(value[8..], out var dateTimeTime))
                        return dateTimeDate.Add(dateTimeTime);
                }
            }

            var timeStr = dataset.GetStringValue(DicomTag.AcquisitionTime)?.Trim();

            if (string.IsNullOrWhiteSpace(timeStr))
                return null;

            if (!TryParseDicomTime(timeStr, out var time))
                return null;

            var dateStr = dataset.GetStringValue(DicomTag.AcquisitionDate)?.Trim();

            if (!string.IsNullOrWhiteSpace(dateStr) &&
                DateTime.TryParseExact(dateStr, "yyyyMMdd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var acquisitionDate))
            {
                return acquisitionDate.Date.Add(time);
            }

            return fallbackDateTime != default
                ? fallbackDateTime.Date.Add(time)
                : (DateTime?)null;
        }
        
        private static bool TryParseDicomTime(string value, out TimeSpan time)
        {
            time = default;

            if (string.IsNullOrWhiteSpace(value))
                return false;

            value = value.Trim();

            var dotIndex = value.IndexOf('.');
            var main = dotIndex >= 0 ? value[..dotIndex] : value;
            var fraction = dotIndex >= 0 ? value[(dotIndex + 1)..] : string.Empty;

            if (main.Length is not (2 or 4 or 6) || !main.All(char.IsDigit))
                return false;

            if (fraction.Length > 0 && !fraction.All(char.IsDigit))
                return false;

            main = main.PadRight(6, '0');

            var normalized = string.IsNullOrEmpty(fraction)
                ? main
                : $"{main}.{(fraction.Length > 6 ? fraction[..6] : fraction.PadRight(6, '0'))}";

            if (!DateTime.TryParseExact(normalized,
                    new[] { "HHmmss", "HHmmss.ffffff" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                return false;

            time = parsed.TimeOfDay;
            return true;
        }
    }
}
