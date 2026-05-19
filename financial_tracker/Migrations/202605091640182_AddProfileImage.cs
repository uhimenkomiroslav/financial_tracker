namespace financial_tracker.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddProfileImage : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Users", "ProfileImagePath", c => c.String());
        }
        
        public override void Down()
        {
            DropColumn("dbo.Users", "ProfileImagePath");
        }
    }
}
