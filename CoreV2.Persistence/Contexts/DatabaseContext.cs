using System;
using System.Collections.Generic;
using CoreV2.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Scaffolding.Internal;

namespace CoreV2.Persistence.Contexts;

public partial class DatabaseContext : DbContext
{
    public DatabaseContext()
    {
    }

    public DatabaseContext(DbContextOptions<DatabaseContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Allergy> Allergies { get; set; }

    public virtual DbSet<AllergyCategory> AllergyCategories { get; set; }

    public virtual DbSet<AllergyUser> AllergyUsers { get; set; }

    public virtual DbSet<ApiKey> ApiKeys { get; set; }

    public virtual DbSet<BloodType> BloodTypes { get; set; }

    public virtual DbSet<BotInfo> BotInfos { get; set; }

    public virtual DbSet<ChatAttachment> ChatAttachments { get; set; }

    public virtual DbSet<ChatInfo> ChatInfos { get; set; }

    public virtual DbSet<ChatMessage> ChatMessages { get; set; }

    public virtual DbSet<ChatMessageReaction> ChatMessageReactions { get; set; }

    public virtual DbSet<ChatParticipant> ChatParticipants { get; set; }

    public virtual DbSet<Country> Countries { get; set; }

    public virtual DbSet<Device> Devices { get; set; }

    public virtual DbSet<Folder> Folders { get; set; }

    public virtual DbSet<Food> Foods { get; set; }

    public virtual DbSet<FoodComponent> FoodComponents { get; set; }

    public virtual DbSet<FriendRequest> FriendRequests { get; set; }

    public virtual DbSet<Friendship> Friendships { get; set; }

    public virtual DbSet<FriendshipHistory> FriendshipHistories { get; set; }

    public virtual DbSet<HealthCondition> HealthConditions { get; set; }

    public virtual DbSet<HealthConditionCategory> HealthConditionCategories { get; set; }

    public virtual DbSet<Language> Languages { get; set; }

    public virtual DbSet<Lifestyle> Lifestyles { get; set; }

    public virtual DbSet<LifestyleCategory> LifestyleCategories { get; set; }

    public virtual DbSet<Medication> Medications { get; set; }

    public virtual DbSet<MedicationCategory> MedicationCategories { get; set; }

    public virtual DbSet<MedicationFrequency> MedicationFrequencies { get; set; }

    public virtual DbSet<MedicationTime> MedicationTimes { get; set; }

    public virtual DbSet<Medium> Media { get; set; }

    public virtual DbSet<MenuTranslationHistory> MenuTranslationHistories { get; set; }

    public virtual DbSet<NotificationHistory> NotificationHistories { get; set; }

    public virtual DbSet<Organization> Organizations { get; set; }

    public virtual DbSet<OrganizationUser> OrganizationUsers { get; set; }

    public virtual DbSet<ReactionType> ReactionTypes { get; set; }

    public virtual DbSet<RefreshToken> RefreshTokens { get; set; }

    public virtual DbSet<S3fileInfo> S3fileInfos { get; set; }

    public virtual DbSet<Severity> Severities { get; set; }

    public virtual DbSet<TranslationHistory> TranslationHistories { get; set; }

    public virtual DbSet<TranslationLanguage> TranslationLanguages { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserHashCode> UserHashCodes { get; set; }

    public virtual DbSet<UserHealthCondition> UserHealthConditions { get; set; }

    public virtual DbSet<UserLifestyle> UserLifestyles { get; set; }

    public virtual DbSet<UserMedication> UserMedications { get; set; }

    public virtual DbSet<UserOtp> UserOtps { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseMySql("server=14.225.220.56;port=15479;database=wayjet_system;user=way_root;password=YmhNWpppahN92AtJotFDoHnCoW38keDp", Microsoft.EntityFrameworkCore.ServerVersion.Parse("8.0.37-mysql"));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder
            .UseCollation("utf8mb4_unicode_ci")
            .HasCharSet("utf8mb4");

        modelBuilder.Entity<Allergy>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("Allergy");

            entity.HasIndex(e => e.AllergyCategoryId, "AllergyCategoryId");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(255);
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.AllergyCategory).WithMany(p => p.Allergies)
                .HasForeignKey(d => d.AllergyCategoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("Allergy_ibfk_1");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.AllergyCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("Allergy_ibfk_2");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.AllergyDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("Allergy_ibfk_4");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.AllergyUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("Allergy_ibfk_3");
        });

        modelBuilder.Entity<AllergyCategory>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("AllergyCategory");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(255);
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.AllergyCategoryCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("AllergyCategory_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.AllergyCategoryDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("AllergyCategory_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.AllergyCategoryUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("AllergyCategory_ibfk_2");
        });

        modelBuilder.Entity<AllergyUser>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("AllergyUser");

            entity.HasIndex(e => e.AllergyId, "AllergyId");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.SeverityId, "SeverityId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.Allergy).WithMany(p => p.AllergyUsers)
                .HasForeignKey(d => d.AllergyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("AllergyUser_ibfk_2");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.AllergyUserCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("AllergyUser_ibfk_4");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.AllergyUserDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("AllergyUser_ibfk_6");

            entity.HasOne(d => d.Severity).WithMany(p => p.AllergyUsers)
                .HasForeignKey(d => d.SeverityId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("AllergyUser_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.AllergyUserUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("AllergyUser_ibfk_5");

            entity.HasOne(d => d.User).WithMany(p => p.AllergyUserUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("AllergyUser_ibfk_1");
        });

        modelBuilder.Entity<ApiKey>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("ApiKey");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.OrganizationId, "OrganizationId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.Property(e => e.ApiKeyValue).HasMaxLength(255);
            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.ExpiryDate).HasColumnType("datetime");
            entity.Property(e => e.IsActive)
                .IsRequired()
                .HasDefaultValueSql("'1'");
            entity.Property(e => e.Status).HasDefaultValueSql("'90'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.ApiKeyCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("ApiKey_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.ApiKeyDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("ApiKey_ibfk_3");

            entity.HasOne(d => d.Organization).WithMany(p => p.ApiKeys)
                .HasForeignKey(d => d.OrganizationId)
                .HasConstraintName("ApiKey_ibfk_5");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.ApiKeyUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("ApiKey_ibfk_2");

            entity.HasOne(d => d.User).WithMany(p => p.ApiKeyUsers)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("ApiKey_ibfk_4");
        });

        modelBuilder.Entity<BloodType>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("BloodType");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(255);
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.BloodTypeCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("BloodType_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.BloodTypeDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("BloodType_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.BloodTypeUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("BloodType_ibfk_2");
        });

        modelBuilder.Entity<BotInfo>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("BotInfo");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.AvatarUrl).HasColumnType("text");
            entity.Property(e => e.Code)
                .HasMaxLength(50)
                .IsFixedLength();
            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Name).HasColumnType("text");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.BotInfoCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("BotInfo_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.BotInfoDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("BotInfo_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.BotInfoUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("BotInfo_ibfk_2");
        });

        modelBuilder.Entity<ChatAttachment>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("ChatAttachment");

            entity.HasIndex(e => e.ChatMessageId, "ChatMessageId");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.FileName).HasColumnType("text");
            entity.Property(e => e.FileUrl).HasColumnType("text");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.ChatMessage).WithMany(p => p.ChatAttachments)
                .HasForeignKey(d => d.ChatMessageId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("ChatAttachment_ibfk_4");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.ChatAttachmentCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("ChatAttachment_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.ChatAttachmentDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("ChatAttachment_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.ChatAttachmentUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("ChatAttachment_ibfk_2");
        });

        modelBuilder.Entity<ChatInfo>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("ChatInfo");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.LastMessageId, "LastMessageId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.AvatarRoomChat).HasColumnType("text");
            entity.Property(e => e.Code)
                .HasMaxLength(50)
                .IsFixedLength();
            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.SessionChatId).HasColumnType("text");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.Title).HasColumnType("text");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.ChatInfoCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("ChatInfo_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.ChatInfoDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("ChatInfo_ibfk_3");

            entity.HasOne(d => d.LastMessage).WithMany(p => p.ChatInfos)
                .HasForeignKey(d => d.LastMessageId)
                .HasConstraintName("ChatInfo_ibfk_4");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.ChatInfoUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("ChatInfo_ibfk_2");
        });

        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("ChatMessage");

            entity.HasIndex(e => e.BotInfoId, "BotInfoId");

            entity.HasIndex(e => e.ChatInfoId, "ChatInfoId");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.ReplyToMessageId, "ReplyToMessageId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.Property(e => e.Code)
                .HasMaxLength(50)
                .IsFixedLength();
            entity.Property(e => e.CreateDate)
                .HasMaxLength(6)
                .HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
            entity.Property(e => e.DeleteDate).HasMaxLength(6);
            entity.Property(e => e.MessageText).HasColumnType("text");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasMaxLength(6);

            entity.HasOne(d => d.BotInfo).WithMany(p => p.ChatMessages)
                .HasForeignKey(d => d.BotInfoId)
                .HasConstraintName("ChatMessage_ibfk_5");

            entity.HasOne(d => d.ChatInfo).WithMany(p => p.ChatMessages)
                .HasForeignKey(d => d.ChatInfoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("ChatMessage_ibfk_7");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.ChatMessageCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("ChatMessage_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.ChatMessageDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("ChatMessage_ibfk_3");

            entity.HasOne(d => d.ReplyToMessage).WithMany(p => p.InverseReplyToMessage)
                .HasForeignKey(d => d.ReplyToMessageId)
                .HasConstraintName("ChatMessage_ibfk_6");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.ChatMessageUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("ChatMessage_ibfk_2");

            entity.HasOne(d => d.User).WithMany(p => p.ChatMessageUsers)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("ChatMessage_ibfk_4");
        });

        modelBuilder.Entity<ChatMessageReaction>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("ChatMessageReaction");

            entity.HasIndex(e => e.ChatMessageId, "ChatMessageId");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.ReactionTypeId, "ReactionTypeId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.ChatMessage).WithMany(p => p.ChatMessageReactions)
                .HasForeignKey(d => d.ChatMessageId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("ChatMessageReaction_ibfk_4");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.ChatMessageReactionCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("ChatMessageReaction_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.ChatMessageReactionDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("ChatMessageReaction_ibfk_3");

            entity.HasOne(d => d.ReactionType).WithMany(p => p.ChatMessageReactions)
                .HasForeignKey(d => d.ReactionTypeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("ChatMessageReaction_ibfk_5");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.ChatMessageReactionUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("ChatMessageReaction_ibfk_2");

            entity.HasOne(d => d.User).WithMany(p => p.ChatMessageReactionUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("ChatMessageReaction_ibfk_6");
        });

        modelBuilder.Entity<ChatParticipant>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("ChatParticipant");

            entity.HasIndex(e => e.BotInfoId, "BotInfoId");

            entity.HasIndex(e => e.ChatInfoId, "ChatInfoId");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.LastReadMessageId, "LastReadMessageId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UnreadCount).HasDefaultValueSql("'0'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.BotInfo).WithMany(p => p.ChatParticipants)
                .HasForeignKey(d => d.BotInfoId)
                .HasConstraintName("ChatParticipant_ibfk_6");

            entity.HasOne(d => d.ChatInfo).WithMany(p => p.ChatParticipants)
                .HasForeignKey(d => d.ChatInfoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("ChatParticipant_ibfk_4");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.ChatParticipantCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("ChatParticipant_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.ChatParticipantDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("ChatParticipant_ibfk_3");

            entity.HasOne(d => d.LastReadMessage).WithMany(p => p.ChatParticipants)
                .HasForeignKey(d => d.LastReadMessageId)
                .HasConstraintName("ChatParticipant_ibfk_7");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.ChatParticipantUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("ChatParticipant_ibfk_2");

            entity.HasOne(d => d.User).WithMany(p => p.ChatParticipantUsers)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("ChatParticipant_ibfk_5");
        });

        modelBuilder.Entity<Country>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("Country");

            entity.HasIndex(e => e.Code, "Code").IsUnique();

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.Code)
                .HasMaxLength(50)
                .IsFixedLength();
            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("now()")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Name).HasColumnType("text");
            entity.Property(e => e.PhonePrefix).HasColumnType("text");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.CountryCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("Country_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.CountryDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("Country_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.CountryUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("Country_ibfk_2");
        });

        modelBuilder.Entity<Device>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("Device");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.DeviceId).HasColumnType("text");
            entity.Property(e => e.FirebaseToken).HasColumnType("text");
            entity.Property(e => e.LastLogoutDate).HasColumnType("datetime");
            entity.Property(e => e.LastOnlineDate).HasColumnType("datetime");
            entity.Property(e => e.SignalRconnectionId)
                .HasColumnType("text")
                .HasColumnName("SignalRConnectionId");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.DeviceCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("Device_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.DeviceDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("Device_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.DeviceUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("Device_ibfk_2");

            entity.HasOne(d => d.User).WithMany(p => p.DeviceUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("Device_ibfk_4");
        });

        modelBuilder.Entity<Folder>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("Folder");

            entity.HasIndex(e => e.Code, "Code").IsUnique();

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.OrganizationId, "OrganizationId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.Code)
                .HasMaxLength(50)
                .IsFixedLength();
            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("now()")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.IsDefault).HasDefaultValueSql("'0'");
            entity.Property(e => e.Name).HasColumnType("text");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.FolderCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("Folder_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.FolderDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("Folder_ibfk_3");

            entity.HasOne(d => d.Organization).WithMany(p => p.Folders)
                .HasForeignKey(d => d.OrganizationId)
                .HasConstraintName("Folder_ibfk_4");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.FolderUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("Folder_ibfk_2");
        });

        modelBuilder.Entity<Food>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("Food");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.HistoryId, "HistoryId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.Calories).HasPrecision(5, 2);
            entity.Property(e => e.Carbohydrates).HasPrecision(5, 2);
            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Description).HasColumnType("text");
            entity.Property(e => e.Fat).HasPrecision(5, 2);
            entity.Property(e => e.Fiber).HasPrecision(5, 2);
            entity.Property(e => e.ImageUrl).HasColumnType("text");
            entity.Property(e => e.Name).HasMaxLength(150);
            entity.Property(e => e.Price).HasPrecision(20, 2);
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.Sugar).HasPrecision(5, 2);
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.FoodCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("Food_ibfk_2");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.FoodDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("Food_ibfk_4");

            entity.HasOne(d => d.History).WithMany(p => p.Foods)
                .HasForeignKey(d => d.HistoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("Food_ibfk_1");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.FoodUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("Food_ibfk_3");
        });

        modelBuilder.Entity<FoodComponent>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("FoodComponent");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.FileInfoId, "FileInfoId");

            entity.HasIndex(e => e.FoodId, "FoodId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(250);
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.FoodComponentCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("FoodComponent_ibfk_3");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.FoodComponentDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("FoodComponent_ibfk_5");

            entity.HasOne(d => d.FileInfo).WithMany(p => p.FoodComponents)
                .HasForeignKey(d => d.FileInfoId)
                .HasConstraintName("FoodComponent_ibfk_2");

            entity.HasOne(d => d.Food).WithMany(p => p.FoodComponents)
                .HasForeignKey(d => d.FoodId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FoodComponent_ibfk_1");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.FoodComponentUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("FoodComponent_ibfk_4");
        });

        modelBuilder.Entity<FriendRequest>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("FriendRequest");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.FromUserId, "FromUserId");

            entity.HasIndex(e => e.ToUserId, "ToUserId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.Code)
                .HasMaxLength(50)
                .IsFixedLength();
            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.InviteMessage).HasColumnType("text");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.FriendRequestCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("FriendRequest_ibfk_3");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.FriendRequestDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("FriendRequest_ibfk_5");

            entity.HasOne(d => d.FromUser).WithMany(p => p.FriendRequestFromUsers)
                .HasForeignKey(d => d.FromUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FriendRequest_ibfk_1");

            entity.HasOne(d => d.ToUser).WithMany(p => p.FriendRequestToUsers)
                .HasForeignKey(d => d.ToUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FriendRequest_ibfk_2");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.FriendRequestUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("FriendRequest_ibfk_4");
        });

        modelBuilder.Entity<Friendship>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("Friendship");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.FriendId, "FriendId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.FriendshipCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("Friendship_ibfk_3");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.FriendshipDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("Friendship_ibfk_5");

            entity.HasOne(d => d.Friend).WithMany(p => p.FriendshipFriends)
                .HasForeignKey(d => d.FriendId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("Friendship_ibfk_2");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.FriendshipUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("Friendship_ibfk_4");

            entity.HasOne(d => d.User).WithMany(p => p.FriendshipUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("Friendship_ibfk_1");
        });

        modelBuilder.Entity<FriendshipHistory>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("FriendshipHistory");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.FriendId, "FriendId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.FriendshipHistoryCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("FriendshipHistory_ibfk_3");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.FriendshipHistoryDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("FriendshipHistory_ibfk_5");

            entity.HasOne(d => d.Friend).WithMany(p => p.FriendshipHistoryFriends)
                .HasForeignKey(d => d.FriendId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FriendshipHistory_ibfk_2");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.FriendshipHistoryUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("FriendshipHistory_ibfk_4");

            entity.HasOne(d => d.User).WithMany(p => p.FriendshipHistoryUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FriendshipHistory_ibfk_1");
        });

        modelBuilder.Entity<HealthCondition>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("HealthCondition");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.HealthConditionCategoryId, "HealthConditionCategoryId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(255);
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.HealthConditionCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("HealthCondition_ibfk_2");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.HealthConditionDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("HealthCondition_ibfk_4");

            entity.HasOne(d => d.HealthConditionCategory).WithMany(p => p.HealthConditions)
                .HasForeignKey(d => d.HealthConditionCategoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("HealthCondition_ibfk_1");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.HealthConditionUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("HealthCondition_ibfk_3");
        });

        modelBuilder.Entity<HealthConditionCategory>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("HealthConditionCategory");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(255);
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.HealthConditionCategoryCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("HealthConditionCategory_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.HealthConditionCategoryDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("HealthConditionCategory_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.HealthConditionCategoryUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("HealthConditionCategory_ibfk_2");
        });

        modelBuilder.Entity<Language>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("Language");

            entity.HasIndex(e => e.Code, "Code").IsUnique();

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.Code)
                .HasMaxLength(50)
                .IsFixedLength();
            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("now()")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Image).HasColumnType("text");
            entity.Property(e => e.Name).HasColumnType("text");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.LanguageCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("Language_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.LanguageDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("Language_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.LanguageUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("Language_ibfk_2");
        });

        modelBuilder.Entity<Lifestyle>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("Lifestyle");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.LifestyleCategoryId, "LifestyleCategoryId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(255);
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.LifestyleCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("Lifestyle_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.LifestyleDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("Lifestyle_ibfk_3");

            entity.HasOne(d => d.LifestyleCategory).WithMany(p => p.Lifestyles)
                .HasForeignKey(d => d.LifestyleCategoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("Lifestyle_ibfk_4");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.LifestyleUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("Lifestyle_ibfk_2");
        });

        modelBuilder.Entity<LifestyleCategory>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("LifestyleCategory");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(255);
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.LifestyleCategoryCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("LifestyleCategory_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.LifestyleCategoryDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("LifestyleCategory_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.LifestyleCategoryUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("LifestyleCategory_ibfk_2");
        });

        modelBuilder.Entity<Medication>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("Medication");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.MedicationCategoryId, "MedicationCategoryId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(255);
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.MedicationCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("Medication_ibfk_2");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.MedicationDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("Medication_ibfk_4");

            entity.HasOne(d => d.MedicationCategory).WithMany(p => p.Medications)
                .HasForeignKey(d => d.MedicationCategoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("Medication_ibfk_1");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.MedicationUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("Medication_ibfk_3");
        });

        modelBuilder.Entity<MedicationCategory>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("MedicationCategory");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(255);
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.MedicationCategoryCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("MedicationCategory_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.MedicationCategoryDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("MedicationCategory_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.MedicationCategoryUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("MedicationCategory_ibfk_2");
        });

        modelBuilder.Entity<MedicationFrequency>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("MedicationFrequency");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(255);
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.MedicationFrequencyCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("MedicationFrequency_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.MedicationFrequencyDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("MedicationFrequency_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.MedicationFrequencyUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("MedicationFrequency_ibfk_2");
        });

        modelBuilder.Entity<MedicationTime>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("MedicationTime");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(255);
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.MedicationTimeCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("MedicationTime_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.MedicationTimeDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("MedicationTime_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.MedicationTimeUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("MedicationTime_ibfk_2");
        });

        modelBuilder.Entity<Medium>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("Medium");

            entity.HasIndex(e => e.Code, "Code").IsUnique();

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.FolderId, "FolderId");

            entity.HasIndex(e => e.OrganizationId, "OrganizationId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.Code)
                .HasMaxLength(50)
                .IsFixedLength();
            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("now()")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Image).HasColumnType("text");
            entity.Property(e => e.Name).HasColumnType("text");
            entity.Property(e => e.Prefix).HasColumnType("text");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.MediumCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("Medium_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.MediumDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("Medium_ibfk_3");

            entity.HasOne(d => d.Folder).WithMany(p => p.Media)
                .HasForeignKey(d => d.FolderId)
                .HasConstraintName("Medium_ibfk_4");

            entity.HasOne(d => d.Organization).WithMany(p => p.Media)
                .HasForeignKey(d => d.OrganizationId)
                .HasConstraintName("Medium_ibfk_5");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.MediumUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("Medium_ibfk_2");
        });

        modelBuilder.Entity<MenuTranslationHistory>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("MenuTranslationHistory");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.FileInfoId, "FileInfoId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.MenuTranslationHistoryCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("MenuTranslationHistory_ibfk_3");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.MenuTranslationHistoryDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("MenuTranslationHistory_ibfk_5");

            entity.HasOne(d => d.FileInfo).WithMany(p => p.MenuTranslationHistories)
                .HasForeignKey(d => d.FileInfoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("MenuTranslationHistory_ibfk_2");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.MenuTranslationHistoryUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("MenuTranslationHistory_ibfk_4");

            entity.HasOne(d => d.User).WithMany(p => p.MenuTranslationHistoryUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("MenuTranslationHistory_ibfk_1");
        });

        modelBuilder.Entity<NotificationHistory>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("NotificationHistory");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.Body).HasColumnType("text");
            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.Data).HasColumnType("json");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.DeviceId).HasColumnType("text");
            entity.Property(e => e.DeviceToken).HasColumnType("text");
            entity.Property(e => e.ErrorCode).HasMaxLength(100);
            entity.Property(e => e.ErrorMessage).HasColumnType("text");
            entity.Property(e => e.ImageUrl).HasColumnType("text");
            entity.Property(e => e.SentDate).HasColumnType("datetime");
            entity.Property(e => e.Title).HasColumnType("text");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.NotificationHistoryCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("NotificationHistory_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.NotificationHistoryDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("NotificationHistory_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.NotificationHistoryUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("NotificationHistory_ibfk_2");
        });

        modelBuilder.Entity<Organization>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("Organization");

            entity.HasIndex(e => e.Code, "Code").IsUnique();

            entity.HasIndex(e => e.CountryId, "CountryId");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.PhoneCountryId, "PhoneCountryId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.Address).HasColumnType("text");
            entity.Property(e => e.Code)
                .HasMaxLength(50)
                .IsFixedLength();
            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("now()")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Email).HasColumnType("text");
            entity.Property(e => e.Logo).HasColumnType("text");
            entity.Property(e => e.Name).HasColumnType("text");
            entity.Property(e => e.Phone).HasColumnType("text");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.Country).WithMany(p => p.OrganizationCountries)
                .HasForeignKey(d => d.CountryId)
                .HasConstraintName("Organization_ibfk_4");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.OrganizationCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("Organization_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.OrganizationDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("Organization_ibfk_3");

            entity.HasOne(d => d.PhoneCountry).WithMany(p => p.OrganizationPhoneCountries)
                .HasForeignKey(d => d.PhoneCountryId)
                .HasConstraintName("Organization_ibfk_5");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.OrganizationUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("Organization_ibfk_2");
        });

        modelBuilder.Entity<OrganizationUser>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("OrganizationUser");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.OrganizationId, "OrganizationId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("now()")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.OrganizationUserCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("OrganizationUser_ibfk_3");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.OrganizationUserDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("OrganizationUser_ibfk_5");

            entity.HasOne(d => d.Organization).WithMany(p => p.OrganizationUsers)
                .HasForeignKey(d => d.OrganizationId)
                .HasConstraintName("OrganizationUser_ibfk_2");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.OrganizationUserUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("OrganizationUser_ibfk_4");

            entity.HasOne(d => d.User).WithMany(p => p.OrganizationUserUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("OrganizationUser_ibfk_1");
        });

        modelBuilder.Entity<ReactionType>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("ReactionType");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.Code)
                .HasMaxLength(50)
                .IsFixedLength();
            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Emoji).HasMaxLength(50);
            entity.Property(e => e.Name).HasMaxLength(255);
            entity.Property(e => e.OrderView).HasDefaultValueSql("'0'");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.ReactionTypeCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("ReactionType_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.ReactionTypeDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("ReactionType_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.ReactionTypeUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("ReactionType_ibfk_2");
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("RefreshToken");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("now()")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Expiration).HasColumnType("datetime");
            entity.Property(e => e.Ipaddress)
                .HasColumnType("text")
                .HasColumnName("IPAddress");
            entity.Property(e => e.IsUsed).HasDefaultValueSql("'0'");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");
            entity.Property(e => e.Value).HasColumnType("text");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.RefreshTokenCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("RefreshToken_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.RefreshTokenDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("RefreshToken_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.RefreshTokenUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("RefreshToken_ibfk_2");

            entity.HasOne(d => d.User).WithMany(p => p.RefreshTokenUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("RefreshToken_ibfk_4");
        });

        modelBuilder.Entity<S3fileInfo>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("S3FileInfo");

            entity.HasIndex(e => e.ChatMessageId, "ChatMessageId");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.FileName).HasMaxLength(255);
            entity.Property(e => e.FileType).HasMaxLength(100);
            entity.Property(e => e.S3bucketName)
                .HasMaxLength(255)
                .HasColumnName("S3BucketName");
            entity.Property(e => e.S3key)
                .HasMaxLength(500)
                .HasColumnName("S3Key");
            entity.Property(e => e.S3region)
                .HasMaxLength(100)
                .HasColumnName("S3Region");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.ChatMessage).WithMany(p => p.S3fileInfos)
                .HasForeignKey(d => d.ChatMessageId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("S3FileInfo_ibfk_5");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.S3fileInfoCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("S3FileInfo_ibfk_2");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.S3fileInfoDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("S3FileInfo_ibfk_4");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.S3fileInfoUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("S3FileInfo_ibfk_3");

            entity.HasOne(d => d.User).WithMany(p => p.S3fileInfoUsers)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("S3FileInfo_ibfk_1");
        });

        modelBuilder.Entity<Severity>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("Severity");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(255);
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.SeverityCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("Severity_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.SeverityDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("Severity_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.SeverityUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("Severity_ibfk_2");
        });

        modelBuilder.Entity<TranslationHistory>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("TranslationHistory");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.Property(e => e.AiReviewInsights).HasColumnType("text");
            entity.Property(e => e.Code)
                .HasMaxLength(50)
                .IsFixedLength();
            entity.Property(e => e.Context).HasColumnType("text");
            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.EmotionType).HasColumnType("text");
            entity.Property(e => e.OriginalText).HasColumnType("text");
            entity.Property(e => e.ReverseTranslation).HasColumnType("text");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.TranslatedText).HasColumnType("text");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.TranslationHistoryCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("TranslationHistory_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.TranslationHistoryDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("TranslationHistory_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.TranslationHistoryUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("TranslationHistory_ibfk_2");

            entity.HasOne(d => d.User).WithMany(p => p.TranslationHistoryUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("TranslationHistory_ibfk_4");
        });

        modelBuilder.Entity<TranslationLanguage>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("TranslationLanguage");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.Code)
                .HasMaxLength(50)
                .IsFixedLength();
            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Name).HasColumnType("text");
            entity.Property(e => e.NativeName).HasColumnType("text");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.TranslationLanguageCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("TranslationLanguage_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.TranslationLanguageDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("TranslationLanguage_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.TranslationLanguageUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("TranslationLanguage_ibfk_2");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("User");

            entity.HasIndex(e => e.BloodTypeId, "BloodTypeId");

            entity.HasIndex(e => e.Code, "Code").IsUnique();

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DefaultOrganizationId, "DefaultOrganizationId");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.Property(e => e.Avatar).HasColumnType("text");
            entity.Property(e => e.BirthDay).HasColumnType("datetime");
            entity.Property(e => e.Code)
                .HasMaxLength(50)
                .IsFixedLength();
            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("now()")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Email).HasColumnType("text");
            entity.Property(e => e.Firstname).HasColumnType("text");
            entity.Property(e => e.FullName).HasColumnType("text");
            entity.Property(e => e.Gender).HasDefaultValueSql("'0'");
            entity.Property(e => e.HealthDocuments).HasColumnType("json");
            entity.Property(e => e.Lastname).HasColumnType("text");
            entity.Property(e => e.Phone).HasColumnType("text");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");
            entity.Property(e => e.UserName).HasColumnType("text");

            entity.HasOne(d => d.BloodType).WithMany(p => p.Users)
                .HasForeignKey(d => d.BloodTypeId)
                .HasConstraintName("User_ibfk_5");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.InverseCreateUserNavigation)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("User_ibfk_1");

            entity.HasOne(d => d.DefaultOrganization).WithMany(p => p.Users)
                .HasForeignKey(d => d.DefaultOrganizationId)
                .HasConstraintName("User_ibfk_4");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.InverseDeleteUserNavigation)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("User_ibfk_3");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.InverseUpdateUserNavigation)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("User_ibfk_2");
        });

        modelBuilder.Entity<UserHashCode>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("UserHashCode");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.HashCode, "HashCode").IsUnique();

            entity.HasIndex(e => e.OrganizationId, "OrganizationId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("now()")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Email).HasColumnType("text");
            entity.Property(e => e.ExpirationDate).HasColumnType("datetime");
            entity.Property(e => e.Firstname).HasColumnType("text");
            entity.Property(e => e.HashCode)
                .HasMaxLength(50)
                .IsFixedLength();
            entity.Property(e => e.IsUsed).HasDefaultValueSql("'0'");
            entity.Property(e => e.Lastname).HasColumnType("text");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.UserHashCodeCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("UserHashCode_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.UserHashCodeDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("UserHashCode_ibfk_3");

            entity.HasOne(d => d.Organization).WithMany(p => p.UserHashCodes)
                .HasForeignKey(d => d.OrganizationId)
                .HasConstraintName("UserHashCode_ibfk_5");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.UserHashCodeUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("UserHashCode_ibfk_2");

            entity.HasOne(d => d.User).WithMany(p => p.UserHashCodeUsers)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("UserHashCode_ibfk_4");
        });

        modelBuilder.Entity<UserHealthCondition>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("UserHealthCondition");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.HealthConditionId, "HealthConditionId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.UserHealthConditionCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("UserHealthCondition_ibfk_3");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.UserHealthConditionDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("UserHealthCondition_ibfk_5");

            entity.HasOne(d => d.HealthCondition).WithMany(p => p.UserHealthConditions)
                .HasForeignKey(d => d.HealthConditionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("UserHealthCondition_ibfk_2");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.UserHealthConditionUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("UserHealthCondition_ibfk_4");

            entity.HasOne(d => d.User).WithMany(p => p.UserHealthConditionUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("UserHealthCondition_ibfk_1");
        });

        modelBuilder.Entity<UserLifestyle>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("UserLifestyle");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.LifestyleId, "LifestyleId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.UserLifestyleCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("UserLifestyle_ibfk_3");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.UserLifestyleDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("UserLifestyle_ibfk_5");

            entity.HasOne(d => d.Lifestyle).WithMany(p => p.UserLifestyles)
                .HasForeignKey(d => d.LifestyleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("UserLifestyle_ibfk_6");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.UserLifestyleUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("UserLifestyle_ibfk_4");

            entity.HasOne(d => d.User).WithMany(p => p.UserLifestyleUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("UserLifestyle_ibfk_1");
        });

        modelBuilder.Entity<UserMedication>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("UserMedication");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.MedicationId, "MedicationId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.HasIndex(e => e.MedicationFrequencyId, "UserMedication_ibfk_3");

            entity.HasIndex(e => e.MedicationTimeId, "UserMedication_ibfk_4");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Dosage).HasMaxLength(255);
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.UserMedicationCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("UserMedication_ibfk_5");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.UserMedicationDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("UserMedication_ibfk_7");

            entity.HasOne(d => d.MedicationFrequency).WithMany(p => p.UserMedications)
                .HasForeignKey(d => d.MedicationFrequencyId)
                .HasConstraintName("UserMedication_ibfk_3");

            entity.HasOne(d => d.Medication).WithMany(p => p.UserMedications)
                .HasForeignKey(d => d.MedicationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("UserMedication_ibfk_2");

            entity.HasOne(d => d.MedicationTime).WithMany(p => p.UserMedications)
                .HasForeignKey(d => d.MedicationTimeId)
                .HasConstraintName("UserMedication_ibfk_4");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.UserMedicationUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("UserMedication_ibfk_6");

            entity.HasOne(d => d.User).WithMany(p => p.UserMedicationUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("UserMedication_ibfk_1");
        });

        modelBuilder.Entity<UserOtp>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("UserOTP");

            entity.HasIndex(e => e.CreateUser, "CreateUser");

            entity.HasIndex(e => e.DeleteUser, "DeleteUser");

            entity.HasIndex(e => e.OrganizationId, "OrganizationId");

            entity.HasIndex(e => e.UpdateUser, "UpdateUser");

            entity.HasIndex(e => e.UserId, "UserId");

            entity.Property(e => e.CreateDate)
                .HasDefaultValueSql("now()")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteDate).HasColumnType("datetime");
            entity.Property(e => e.Email).HasColumnType("text");
            entity.Property(e => e.ExpirationDate).HasColumnType("datetime");
            entity.Property(e => e.Firstname).HasColumnType("text");
            entity.Property(e => e.IsUsed).HasDefaultValueSql("'0'");
            entity.Property(e => e.Lastname).HasColumnType("text");
            entity.Property(e => e.Otp)
                .HasMaxLength(50)
                .IsFixedLength()
                .HasColumnName("OTP");
            entity.Property(e => e.Status).HasDefaultValueSql("'10'");
            entity.Property(e => e.UpdateDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreateUserNavigation).WithMany(p => p.UserOtpCreateUserNavigations)
                .HasForeignKey(d => d.CreateUser)
                .HasConstraintName("UserOTP_ibfk_1");

            entity.HasOne(d => d.DeleteUserNavigation).WithMany(p => p.UserOtpDeleteUserNavigations)
                .HasForeignKey(d => d.DeleteUser)
                .HasConstraintName("UserOTP_ibfk_3");

            entity.HasOne(d => d.Organization).WithMany(p => p.UserOtps)
                .HasForeignKey(d => d.OrganizationId)
                .HasConstraintName("UserOTP_ibfk_5");

            entity.HasOne(d => d.UpdateUserNavigation).WithMany(p => p.UserOtpUpdateUserNavigations)
                .HasForeignKey(d => d.UpdateUser)
                .HasConstraintName("UserOTP_ibfk_2");

            entity.HasOne(d => d.User).WithMany(p => p.UserOtpUsers)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("UserOTP_ibfk_4");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
