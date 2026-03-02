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
        modelBuilder.Entity<AiDiagnostic>(entity =>
        {
            entity.HasKey(e => e.DiagnosisId).HasName("PK__ai_diagn__D49E32B46B393C5B");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Patient).WithMany(p => p.AiDiagnostics).HasConstraintName("FK__ai_diagno__patie__5165187F");
        });

        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.HasKey(e => e.AppointmentId).HasName("PK__appointm__A50828FCC1654F8E");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.IsFollowUp).HasDefaultValue(false);
            entity.Property(e => e.Status).HasDefaultValue("Scheduled");

            entity.HasOne(d => d.Doctor).WithMany(p => p.Appointments).HasConstraintName("FK__appointme__docto__4D94879B");

            entity.HasOne(d => d.Patient).WithMany(p => p.Appointments).HasConstraintName("FK__appointme__patie__4CA06362");
        });

        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.HasKey(e => e.MessageId).HasName("PK__chat_mes__0BBF6EE643063B9F");

            entity.Property(e => e.Timestamp).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Appointment).WithMany(p => p.ChatMessages).HasConstraintName("FK__chat_mess__appoi__6EF57B66");

            entity.HasOne(d => d.Sender).WithMany(p => p.ChatMessages).HasConstraintName("FK__chat_mess__sende__6FE99F9F");
        });

        modelBuilder.Entity<Doctor>(entity =>
        {
            entity.HasKey(e => e.DoctorId).HasName("PK__doctors__F39935643B5F6812");

            entity.Property(e => e.ConsultationFee).HasDefaultValue(0.00m);
            entity.Property(e => e.Rating).HasDefaultValue(0.0m);

            entity.HasOne(d => d.User).WithOne(p => p.Doctor)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK__doctors__user_id__440B1D61");
        });

        modelBuilder.Entity<DoctorSchedule>(entity =>
        {
            entity.HasKey(e => e.ScheduleId).HasName("PK__doctor_s__C46A8A6FAA383CBA");

            entity.HasOne(d => d.Doctor).WithMany(p => p.DoctorSchedules)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK__doctor_sc__docto__46E78A0C");
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.HasKey(e => e.InvoiceId).HasName("PK__invoices__F58DFD49C6B650D5");

            entity.Property(e => e.GeneratedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Status).HasDefaultValue("Unpaid");
            entity.Property(e => e.Tax).HasDefaultValue(0.00m);

            entity.HasOne(d => d.Appointment).WithMany(p => p.Invoices).HasConstraintName("FK__invoices__appoin__75A278F5");

            entity.HasOne(d => d.Patient).WithMany(p => p.Invoices).HasConstraintName("FK__invoices__patien__76969D2E");
        });

        modelBuilder.Entity<MedicalRecord>(entity =>
        {
            entity.HasKey(e => e.RecordId).HasName("PK__medical___BFCFB4DDA7F45AD0");

            entity.Property(e => e.ApprovalStatus).HasDefaultValue("Approved");
            entity.Property(e => e.RecordDate).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Appointment).WithMany(p => p.MedicalRecords).HasConstraintName("FK__medical_r__appoi__5812160E");

            entity.HasOne(d => d.Doctor).WithMany(p => p.MedicalRecords).HasConstraintName("FK__medical_r__docto__571DF1D5");

            entity.HasOne(d => d.Patient).WithMany(p => p.MedicalRecords).HasConstraintName("FK__medical_r__patie__5629CD9C");
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.NotificationId).HasName("PK__notifica__E059842FF4DF20A5");

            entity.Property(e => e.IsRead).HasDefaultValue(false);
            entity.Property(e => e.SentAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Type).HasDefaultValue("In-App");

            entity.HasOne(d => d.User).WithMany(p => p.Notifications).HasConstraintName("FK__notificat__user___7C4F7684");
        });

        modelBuilder.Entity<Patient>(entity =>
        {
            entity.HasKey(e => e.PatientId).HasName("PK__patients__4D5CE476BAE67A55");

            entity.HasOne(d => d.User).WithOne(p => p.Patient)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK__patients__user_i__3E52440B");
        });

        modelBuilder.Entity<PatientDocument>(entity =>
        {
            entity.HasKey(e => e.DocumentId).HasName("PK__patient___9666E8AC68822BF7");

            entity.Property(e => e.UploadedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Patient).WithMany(p => p.PatientDocuments).HasConstraintName("FK__patient_d__patie__5BE2A6F2");

            entity.HasOne(d => d.Record).WithMany(p => p.PatientDocuments).HasConstraintName("FK__patient_d__recor__5CD6CB2B");
        });

        modelBuilder.Entity<Prescription>(entity =>
        {
            entity.HasKey(e => e.PrescriptionId).HasName("PK__prescrip__3EE444F83329C414");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Doctor).WithMany(p => p.Prescriptions).HasConstraintName("FK__prescript__docto__628FA481");

            entity.HasOne(d => d.Patient).WithMany(p => p.Prescriptions).HasConstraintName("FK__prescript__patie__619B8048");

            entity.HasOne(d => d.Record).WithMany(p => p.Prescriptions).HasConstraintName("FK__prescript__recor__60A75C0F");
        });

        modelBuilder.Entity<PrescriptionMedicine>(entity =>
        {
            entity.HasKey(e => e.PmId).HasName("PK__prescrip__26B1033624A8A2CA");

            entity.HasOne(d => d.Prescription).WithMany(p => p.PrescriptionMedicines)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK__prescript__presc__656C112C");
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.HasKey(e => e.ReviewId).HasName("PK__reviews__60883D90DF167A5B");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Appointment).WithMany(p => p.Reviews).HasConstraintName("FK__reviews__appoint__693CA210");

            entity.HasOne(d => d.Doctor).WithMany(p => p.Reviews).HasConstraintName("FK__reviews__doctor___6B24EA82");

            entity.HasOne(d => d.Patient).WithMany(p => p.Reviews).HasConstraintName("FK__reviews__patient__6A30C649");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PK__users__B9BE370FC962E89A");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Status).HasDefaultValue("ACTIVE");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
