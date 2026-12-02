namespace MediHub.Infrastructure.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class OrdenesDeCompra : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.OrdenDeCompra",
                c => new
                    {
                        IdOrden = c.Int(nullable: false, identity: true),
                        CodigoDeRastreo = c.Guid(nullable: false),
                        IdLicitacion = c.Int(nullable: false),
                        IdOferta = c.Int(nullable: false),
                        IdProveedor = c.Int(nullable: false),
                        Monto = c.Decimal(nullable: false, precision: 18, scale: 2),
                        DireccionDeEntrega = c.String(nullable: false, maxLength: 300, unicode: false),
                        Observaciones = c.String(maxLength: 500, unicode: false),
                        FechaDeEntregaEstimada = c.DateTime(nullable: false),
                        Estado = c.Int(nullable: false),
                        MotivoDeCancelacion = c.String(maxLength: 300, unicode: false),
                        FechaDeRegistro = c.DateTime(nullable: false),
                        FechaDeModificacion = c.DateTime(),
                    })
                .PrimaryKey(t => t.IdOrden)
                .ForeignKey("dbo.Licitacion", t => t.IdLicitacion)
                .ForeignKey("dbo.Oferta", t => t.IdOferta)
                .ForeignKey("dbo.Proveedor", t => t.IdProveedor)
                .Index(t => t.CodigoDeRastreo, unique: true, name: "IX_OrdenDeCompra_CodigoDeRastreo")
                .Index(t => t.IdLicitacion, unique: true, name: "IX_OrdenDeCompra_IdLicitacion")
                .Index(t => t.IdOferta)
                .Index(t => t.IdProveedor);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.OrdenDeCompra", "IdProveedor", "dbo.Proveedor");
            DropForeignKey("dbo.OrdenDeCompra", "IdOferta", "dbo.Oferta");
            DropForeignKey("dbo.OrdenDeCompra", "IdLicitacion", "dbo.Licitacion");
            DropIndex("dbo.OrdenDeCompra", new[] { "IdProveedor" });
            DropIndex("dbo.OrdenDeCompra", new[] { "IdOferta" });
            DropIndex("dbo.OrdenDeCompra", "IX_OrdenDeCompra_IdLicitacion");
            DropIndex("dbo.OrdenDeCompra", "IX_OrdenDeCompra_CodigoDeRastreo");
            DropTable("dbo.OrdenDeCompra");
        }
    }
}
