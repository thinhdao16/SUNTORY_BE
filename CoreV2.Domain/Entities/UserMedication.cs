using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class UserMedication
{
    public ulong Id { get; set; }

    public ulong UserId { get; set; }

    public ulong MedicationId { get; set; }

    public string? Dosage { get; set; }

    public ulong? MedicationFrequencyId { get; set; }

    public ulong? MedicationTimeId { get; set; }

    public DateTime? CreateDate { get; set; }

    public ulong? CreateUser { get; set; }

    public DateTime? UpdateDate { get; set; }

    public ulong? UpdateUser { get; set; }

    public DateTime? DeleteDate { get; set; }

    public ulong? DeleteUser { get; set; }

    public virtual User? CreateUserNavigation { get; set; }

    public virtual User? DeleteUserNavigation { get; set; }

    public virtual Medication Medication { get; set; } = null!;

    public virtual MedicationFrequency? MedicationFrequency { get; set; }

    public virtual MedicationTime? MedicationTime { get; set; }

    public virtual User? UpdateUserNavigation { get; set; }

    public virtual User User { get; set; } = null!;
}
