namespace financial_tracker.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddHiddenRating : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Users", "IsHiddenInRating", c => c.Boolean(nullable: false));
        }
        
        public override void Down()
        {
            DropColumn("dbo.Users", "IsHiddenInRating");
        }
    }
}
