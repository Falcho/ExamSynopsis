using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ExamSynopsis.Migrations
{
    /// <inheritdoc />
    public partial class AddConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_audited_pages_users_updated_by",
                table: "audited_pages");

            migrationBuilder.DropForeignKey(
                name: "fk_page_audit_entries_audited_pages_page_id",
                table: "page_audit_entries");

            migrationBuilder.DropForeignKey(
                name: "fk_page_audit_entries_users_changed_by",
                table: "page_audit_entries");

            migrationBuilder.DropForeignKey(
                name: "fk_page_revisions_users_created_by",
                table: "page_revisions");

            migrationBuilder.DropForeignKey(
                name: "fk_page_revisions_versioned_pages_page_id",
                table: "page_revisions");

            migrationBuilder.AlterColumn<int>(
                name: "id",
                table: "versioned_pages",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn)
                .OldAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AlterColumn<int>(
                name: "id",
                table: "users",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn)
                .OldAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AlterColumn<int>(
                name: "id",
                table: "page_audit_entries",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn)
                .OldAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AlterColumn<int>(
                name: "id",
                table: "audited_pages",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn)
                .OldAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AddCheckConstraint(
                name: "ck_page_revisions_revision_number",
                table: "page_revisions",
                sql: "revision_number > 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_page_audit_entries_old_content",
                table: "page_audit_entries",
                sql: "(operation = 'INSERT') = (old_content is null)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_page_audit_entries_operation",
                table: "page_audit_entries",
                sql: "operation in ('INSERT', 'UPDATE')");

            migrationBuilder.AddForeignKey(
                name: "fk_audited_pages_users_updated_by",
                table: "audited_pages",
                column: "updated_by",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_page_audit_entries_audited_pages_page_id",
                table: "page_audit_entries",
                column: "page_id",
                principalTable: "audited_pages",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_page_audit_entries_users_changed_by",
                table: "page_audit_entries",
                column: "changed_by",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_page_revisions_users_created_by",
                table: "page_revisions",
                column: "created_by",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_page_revisions_versioned_pages_page_id",
                table: "page_revisions",
                column: "page_id",
                principalTable: "versioned_pages",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_audited_pages_users_updated_by",
                table: "audited_pages");

            migrationBuilder.DropForeignKey(
                name: "fk_page_audit_entries_audited_pages_page_id",
                table: "page_audit_entries");

            migrationBuilder.DropForeignKey(
                name: "fk_page_audit_entries_users_changed_by",
                table: "page_audit_entries");

            migrationBuilder.DropForeignKey(
                name: "fk_page_revisions_users_created_by",
                table: "page_revisions");

            migrationBuilder.DropForeignKey(
                name: "fk_page_revisions_versioned_pages_page_id",
                table: "page_revisions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_page_revisions_revision_number",
                table: "page_revisions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_page_audit_entries_old_content",
                table: "page_audit_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_page_audit_entries_operation",
                table: "page_audit_entries");

            migrationBuilder.AlterColumn<int>(
                name: "id",
                table: "versioned_pages",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn)
                .OldAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn);

            migrationBuilder.AlterColumn<int>(
                name: "id",
                table: "users",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn)
                .OldAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn);

            migrationBuilder.AlterColumn<int>(
                name: "id",
                table: "page_audit_entries",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn)
                .OldAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn);

            migrationBuilder.AlterColumn<int>(
                name: "id",
                table: "audited_pages",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn)
                .OldAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn);

            migrationBuilder.AddForeignKey(
                name: "fk_audited_pages_users_updated_by",
                table: "audited_pages",
                column: "updated_by",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_page_audit_entries_audited_pages_page_id",
                table: "page_audit_entries",
                column: "page_id",
                principalTable: "audited_pages",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_page_audit_entries_users_changed_by",
                table: "page_audit_entries",
                column: "changed_by",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_page_revisions_users_created_by",
                table: "page_revisions",
                column: "created_by",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_page_revisions_versioned_pages_page_id",
                table: "page_revisions",
                column: "page_id",
                principalTable: "versioned_pages",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
