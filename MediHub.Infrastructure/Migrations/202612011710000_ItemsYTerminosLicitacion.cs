namespace MediHub.Infrastructure.Migrations
{
    using System;
    using System.Data.Entity.Migrations;

    public partial class ItemsYTerminosLicitacion : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.ItemLicitacion",
                c => new
                    {
                        IdItemLicitacion = c.Int(nullable: false, identity: true),
                        IdLicitacion = c.Int(nullable: false),
                        Descripcion = c.String(nullable: false, maxLength: 500, unicode: false),
                        Cantidad = c.Decimal(nullable: false, precision: 18, scale: 4),
                        Unidad = c.String(nullable: false, maxLength: 50, unicode: false),
                        VidaUtilMinimaMeses = c.Int(nullable: false),
                        RequiereCadenaDeFrio = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.IdItemLicitacion)
                .ForeignKey("dbo.Licitacion", t => t.IdLicitacion)
                .Index(t => t.IdLicitacion);

            AddColumn("dbo.Licitacion", "RutaTerminos", c => c.String(maxLength: 500, unicode: false));
        }

        public override void Down()
        {
            DropForeignKey("dbo.ItemLicitacion", "IdLicitacion", "dbo.Licitacion");
            DropIndex("dbo.ItemLicitacion", new[] { "IdLicitacion" });
            DropColumn("dbo.Licitacion", "RutaTerminos");
            DropTable("dbo.ItemLicitacion");
        }
    }
}
