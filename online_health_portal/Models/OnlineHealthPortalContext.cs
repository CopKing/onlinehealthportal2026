using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace online_health_portal.Models;

public partial class OnlineHealthPortalContext : DbContext
{
    public OnlineHealthPortalContext()
    {
    }

    public OnlineHealthPortalContext(DbContextOptions<OnlineHealthPortalContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AiDiagnostic> AiDiagnostics { get; set; }

    public virtual DbSet<Appointment> Appointments { get; set; }

    public virtual DbSet<ChatMessage> ChatMessages { get; set; }

    public virtual DbSet<Doctor> Doctors { get; set; }

    public virtual DbSet<DoctorSchedule> DoctorSchedules { get; set; }

    public virtual DbSet<Invoice> Invoices { get; set; }

    public virtual DbSet<MedicalRecord> MedicalRecords { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<Patient> Patients { get; set; }

    public virtual DbSet<PatientDocument> PatientDocuments { get; set; }

    public virtual DbSet<Prescription> Prescriptions { get; set; }

    public virtual DbSet<PrescriptionMedicine> PrescriptionMedicines { get; set; }

    public virtual DbSet<Review> Reviews { get; set; }

    public virtual DbSet<User> Users { get; set; }



    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // --- FIX PATIENTS (Solves your current error) ---
        modelBuilder.Entity<Patient>(entity =>
        {
            entity.ToTable("patients"); // Table name

            // Map every property explicitly to the PascalCase SQL column
            entity.Property(e => e.PatientId).HasColumnName("PatientId");
            entity.Property(e => e.UserId).HasColumnName("UserId");
            entity.Property(e => e.FirstName).HasColumnName("FirstName");
            entity.Property(e => e.LastName).HasColumnName("LastName");
            entity.Property(e => e.Dob).HasColumnName("Dob");
            entity.Property(e => e.Gender).HasColumnName("Gender");
            entity.Property(e => e.Phone).HasColumnName("Phone");
            entity.Property(e => e.Address).HasColumnName("Address");
            entity.Property(e => e.BloodGroup).HasColumnName("BloodGroup");
            entity.Property(e => e.InsuranceProvider).HasColumnName("InsuranceProvider");
            entity.Property(e => e.InsurancePolicyNo).HasColumnName("InsurancePolicyNo");
            entity.Property(e => e.ProfileImage).HasColumnName("ProfileImage");
        });

        // --- FIX DOCTORS (Prevents future errors) ---
        modelBuilder.Entity<Doctor>(entity =>
        {
            entity.ToTable("doctors");

            entity.Property(e => e.DoctorId).HasColumnName("DoctorId");
            entity.Property(e => e.UserId).HasColumnName("UserId");
            entity.Property(e => e.FirstName).HasColumnName("FirstName");
            entity.Property(e => e.LastName).HasColumnName("LastName");
            entity.Property(e => e.Specialization).HasColumnName("Specialization");
            entity.Property(e => e.Qualification).HasColumnName("Qualification");
            entity.Property(e => e.ExperienceYears).HasColumnName("ExperienceYears");
            entity.Property(e => e.Phone).HasColumnName("Phone");
            entity.Property(e => e.ConsultationFee).HasColumnName("ConsultationFee");
            entity.Property(e => e.Bio).HasColumnName("Bio");
            entity.Property(e => e.Rating).HasColumnName("Rating");
            entity.Property(e => e.Location).HasColumnName("Location");
            entity.Property(e => e.LanguagesSpoken).HasColumnName("LanguagesSpoken");
            entity.Property(e => e.ProfileImage).HasColumnName("ProfileImage");
            // Note: Your SQL shows a 'Gender' column in Doctors too
            entity.Property(e => e.Gender).HasColumnName("Gender");
        });

        // --- FIX USERS ---
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");

            entity.Property(e => e.UserId).HasColumnName("UserId");
            entity.Property(e => e.Email).HasColumnName("Email");
            entity.Property(e => e.PasswordHash).HasColumnName("PasswordHash");
            entity.Property(e => e.Role).HasColumnName("role"); // This one is lowercase in DB
            entity.Property(e => e.CreatedAt).HasColumnName("CreatedAt");
            entity.Property(e => e.Status).HasColumnName("Status");
            entity.Property(e => e.FirstName).HasColumnName("FirstName");
            entity.Property(e => e.LastName).HasColumnName("LastName");
            entity.Property(e => e.Phone).HasColumnName("Phone");
            entity.Property(e => e.Gender).HasColumnName("Gender");
            entity.Property(e => e.Dob).HasColumnName("Dob");
        });

        // --- FIX APPOINTMENTS (From previous fix) ---
        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.ToTable("appointments");
            entity.Property(e => e.AppointmentId).HasColumnName("AppointmentId");
            entity.Property(e => e.PatientId).HasColumnName("PatientId");
            entity.Property(e => e.DoctorId).HasColumnName("DoctorId");
            entity.Property(e => e.AppointmentDate).HasColumnName("AppointmentDate");
            entity.Property(e => e.ConsultationType).HasColumnName("ConsultationType");
            entity.Property(e => e.StartTime).HasColumnName("StartTime");
            entity.Property(e => e.MeetingLink).HasColumnName("MeetingLink");
            entity.Property(e => e.IsFollowUp).HasColumnName("IsFollowUp");
            entity.Property(e => e.Status).HasColumnName("status"); // lowercase in DB
            entity.Property(e => e.CreatedAt).HasColumnName("created_at"); // snake_case in DB
        });

        // --- FIX MEDICAL RECORDS ---
        modelBuilder.Entity<MedicalRecord>(entity =>
        {
            entity.ToTable("medical_records");
            entity.Property(e => e.RecordId).HasColumnName("RecordId");
            entity.Property(e => e.PatientId).HasColumnName("PatientId");
            entity.Property(e => e.DoctorId).HasColumnName("DoctorId");
            entity.Property(e => e.AppointmentId).HasColumnName("AppointmentId");
            entity.Property(e => e.RecordDate).HasColumnName("RecordDate");
            entity.Property(e => e.ApprovalStatus).HasColumnName("ApprovalStatus");
        });


    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
