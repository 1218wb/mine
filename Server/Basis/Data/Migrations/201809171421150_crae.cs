namespace Basis.Data.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class crae : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.Players",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        LoginId = c.String(maxLength: 32, fixedLength: true, unicode: false, storeType: "char"),
                        Nickname = c.String(maxLength: 32, fixedLength: true, unicode: false, storeType: "char"),
                        Lv = c.Int(nullable: false),
                        Exp = c.Int(nullable: false),
                        Chip = c.Decimal(nullable: false, precision: 28, scale: 0),
                        Ruby = c.Int(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => t.LoginId, unique: true)
                .Index(t => t.Nickname);
            
        }
        
        public override void Down()
        {
            DropIndex("dbo.Players", new[] { "Nickname" });
            DropIndex("dbo.Players", new[] { "LoginId" });
            DropTable("dbo.Players");
        }
    }
}
