using System;
using DataBaseGenerator.Core.LiteDbGenerator.LiteDbModels;
using DataBaseGenerator.Core.LiteDbGenerator.Models;

namespace DataBaseGenerator.UI.Wpf.DicomFileParser
{
    public static class PatientIdentity
    {
        public static string BuildKey(string patientId, string lastName, string firstName, DateTime? birthDate)
        {
            return string.Join(
                "|",
                Normalize(patientId),
                Normalize(lastName),
                Normalize(firstName),
                birthDate?.ToString("yyyyMMdd") ?? string.Empty);
        }

        public static string BuildKey(this PatientLiteDb patient)
        {
            return BuildKey(patient.PatientID, patient.LastName, patient.FirstName, patient.BirthDate);
        }

        public static string BuildKey(this LitePatient patient)
        {
            return BuildKey(patient.PatientId, patient.LastName, patient.FirstName, patient.BirthDate);
        }

        private static string Normalize(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            return string.Join(' ', value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
                .ToUpperInvariant();
        }
    }
}
