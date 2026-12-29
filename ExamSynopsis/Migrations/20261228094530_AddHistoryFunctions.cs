using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExamSynopsis.Migrations
{
    /// <inheritdoc />
    public partial class AddHistoryFunctions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // #11: Skriver til loggen, når en side oprettes eller ændres
            migrationBuilder.Sql("""
                create function log_page_change() returns trigger
                language plpgsql as $$
                begin
                    insert into page_audit_entries (page_id, operation, old_content, changed_by, changed_at_utc)
                    values (
                        new.id,
                        tg_op,
                        case when tg_op = 'UPDATE' then old.content end,
                        new.updated_by,
                        new.updated_at_utc
                    );
                    return new;
                end;
                $$;

                create trigger audited_pages_log_change
                after insert or update on audited_pages
                for each row execute function log_page_change();
                """);

            // #11: Historik må hverken ændres eller slettes
            migrationBuilder.Sql("""
                create function reject_history_change() returns trigger
                language plpgsql as $$
                begin
                    raise exception '% is append-only', tg_table_name;
                end;
                $$;

                create trigger page_audit_entries_append_only
                before update or delete on page_audit_entries
                for each row execute function reject_history_change();

                create trigger page_revisions_append_only
                before update or delete on page_revisions
                for each row execute function reject_history_change();
                """);

            // #12: Model A
            migrationBuilder.Sql("""
                create function get_audited_page_at(p_page_id int, p_at_utc timestamptz)
                returns table (content text, edited_by int, edited_at_utc timestamptz)
                language sql stable as $$
                    select
                        coalesce(
                            (select later.old_content
                            from page_audit_entries later
                            where later.page_id = p_page_id
                            and later.changed_at_utc > p_at_utc
                            order by later.changed_at_utc, later.id
                            limit 1),
                            p.content),
                        e.changed_by,
                        e.changed_at_utc
                    from audited_pages p
                    join page_audit_entries e on e.page_id = p.id
                    where p.id = p_page_id
                    and e.changed_at_utc <= p_at_utc
                    order by e.changed_at_utc desc, e.id desc
                    limit 1;
                $$;
                """);

            // #12: Model B
            migrationBuilder.Sql("""
                create function get_versioned_page_at(p_page_id int, p_at_utc timestamptz)
                returns table (content text, edited_by int, edited_at_utc timestamptz)
                language sql stable as $$
                    select r.content, r.created_by, r.created_at_utc
                    from page_revisions r
                    where r.page_id = p_page_id
                    and r.created_at_utc <= p_at_utc
                    order by r.revision_number desc
                    limit 1;
                $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        migrationBuilder.Sql("""
            drop function get_versioned_page_at(int, timestamptz);
            drop function get_audited_page_at(int, timestamptz);
            drop trigger page_revisions_append_only on page_revisions;
            drop trigger page_audit_entries_append_only on page_audit_entries;
            drop trigger audited_pages_log_change on audited_pages;
            drop function reject_history_change();
            drop function log_page_change();
        """);
        }
    }
}
