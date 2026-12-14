using System;

namespace DataBaseGenerator.Core.LiteDbGenerator.Models
{
    public sealed class PlannedStudyDoseRecord
    {
        public string IrradiationEventUid { get; set; } = string.Empty;

        public string ReferencedSopInstanceUid { get; set; }

        public string ReferencedSeriesInstanceUid { get; set; }

        public string ReferencedSopClassUid { get; set; }

        public bool HasImage { get; set; }

        public double EffectiveDosemSv { get; set; }

        public double AreaProductDoseDecigrays { get; set; }

        public double EntranceDoseMilligrays { get; set; }

        public string Source { get; set; } = "Dosimeter";

        public string CalculationType { get; set; }

        public string AnatomicRegionCodeValue { get; set; }

        public string AnatomicRegionCodingScheme { get; set; }

        public string AnatomicRegionCodeMeaning { get; set; }

        public string ViewCodeValue { get; set; }

        public double? TubeVoltageKvp { get; set; }

        public double? TubeCurrentMa { get; set; }

        public double? ExposureTimeMs { get; set; }

        public double? Mas { get; set; }

        public double? CollimatedFieldWidthMm { get; set; }

        public double? CollimatedFieldHeightMm { get; set; }

        public double? DistanceSourceToDetectorMm { get; set; }

        public string DetectorManufacturer { get; set; }

        public string DetectorModelName { get; set; }

        public string DetectorSerialNumber { get; set; }

        public DateTime Timestamp { get; set; }
    }
}
