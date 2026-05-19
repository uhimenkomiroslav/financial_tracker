namespace financial_tracker.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddRegistrationDateFinal : DbMigration
    {
        public override void Up()
        {
            // 1. Додаємо колонку, якщо її немає
            Sql("IF NOT EXISTS (SELECT * FROM sys.columns WHERE Name = 'RegistrationDate' AND Object_ID = OBJECT_ID('dbo.Users')) " +
                "ALTER TABLE dbo.Users ADD RegistrationDate DATETIME NOT NULL DEFAULT GETDATE()");

            // 2. Створюємо таблицю CompletedQuests, ТІЛЬКИ якщо її немає
            // (Хоча на скриншоті вона є, це застрахує від помилок)
            Sql("IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[CompletedQuests]') AND type in (N'U')) " +
                "CREATE TABLE [dbo].[CompletedQuests](" +
                "[Id] [int] IDENTITY(1,1) NOT NULL, [UserId] [int] NOT NULL, [QuestId] [int] NOT NULL, " +
                "[CompletionDate] [datetime] NOT NULL, [PointsAwarded] [int] NOT NULL, " +
                "CONSTRAINT [PK_dbo.CompletedQuests] PRIMARY KEY CLUSTERED ([Id] ASC))");
        }

        public override void Down()
        {
            AlterColumn("dbo.Quests", "GoalValue", c => c.Decimal(nullable: false, precision: 18, scale: 2));
            AlterColumn("dbo.Transactions", "Type", c => c.String());
            DropColumn("dbo.Users", "RegistrationDate");
            DropColumn("dbo.Transactions", "Note");
            DropColumn("dbo.Transactions", "Category");
            DropTable("dbo.CompletedQuests");
            RenameIndex(table: "dbo.Transactions", name: "IX_Category_Id", newName: "IX_CategoryId");
            RenameColumn(table: "dbo.Transactions", name: "Category_Id", newName: "CategoryId");
            CreateIndex("dbo.Transactions", "UserId");
            AddForeignKey("dbo.Transactions", "UserId", "dbo.Users", "Id", cascadeDelete: true);
        }
    }
}
