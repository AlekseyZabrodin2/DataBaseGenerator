using System;
using DataBaseGenerator.Core.LiteDbGenerator.LiteDbModels;
using DataBaseGenerator.Core.LiteDbGenerator.Models;

namespace DataBaseGenerator.Core.LiteDbGenerator.Mappings
{
    public static class PatientMapper
    {
        public static LitePatient ToLite(PatientLiteDb patient)
        {
            var entity = new LitePatient
            {
                PatientId = patient.PatientID,
                LastName = patient.LastName,
                FirstName = patient.FirstName,
                MiddleName = patient.MiddleName,
                FullName = !string.IsNullOrWhiteSpace(patient.FullName)
                    ? patient.FullName
                    : $"{patient.LastName} {patient.FirstName} {patient.MiddleName}".Trim(),
                Sex = patient.Sex,
                BirthDate = patient.BirthDate,
                Address = patient.Address,
                Phone = patient.Phone,
                Comments = patient.Comments,
                Occupation = patient.Occupation
            };

            if (ObjectIdMapper.TryParse(patient.Id, out var objectId))
            {
                entity.Id = objectId;
            }

            return entity;
        }

        public static PatientLiteDb ToDomain(LitePatient entity)
        {
            return new PatientLiteDb
            {
                Id = ObjectIdMapper.ToString(entity.Id),
                PatientID = entity.PatientId,
                LastName = entity.LastName,
                FirstName = entity.FirstName,
                MiddleName = entity.MiddleName,
                FullName = !string.IsNullOrWhiteSpace(entity.FullName)
                    ? entity.FullName
                    : $"{entity.LastName} {entity.FirstName} {entity.MiddleName}".Trim(),
                Sex = entity.Sex,
                BirthDate = entity.BirthDate,
                Age = CalculateAge(entity.BirthDate),
                Address = entity.Address,
                Phone = entity.Phone,
                Comments = entity.Comments,
                Occupation = entity.Occupation
            };
        }

        private static string CalculateAge(DateTime? birthDate)
        {
            if (!birthDate.HasValue)
                return string.Empty;

            var today = DateTime.Today;
            var age = today.Year - birthDate.Value.Year;

            if (birthDate.Value.Date > today.AddYears(-age))
                age--;

            return $"{age:000}Y";
        }
    }
}
