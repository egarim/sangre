// PostgreSQL from C#: rows come back as JSON and are read with Json. SANGRE_PG names the database, as an address:
//   SANGRE_PG=postgres://user@127.0.0.1:5432/database ./out/sql/sql
using System;
using Sangre;

static class SqlSample
{
    static void Main()
    {
        var db = Environment.GetEnvironmentVariable("SANGRE_PG") ?? "";
        if (db == "") { Console.WriteLine("set SANGRE_PG to a PostgreSQL address"); return; }
        var none = new string[0];
        Sql.Query(db, "drop table if exists sangre_people", none);
        Console.WriteLine($"create: {Sql.Query(db, "create table sangre_people (id serial primary key, name text not null, seats int, rate numeric(8,2), active boolean, born date, extra jsonb)", none)}");
        var names = new[] { "Ana O'Neil", "Bruno \"B\"", "Carla" };
        for (var i = 0; i < names.Length; i++)
            Console.WriteLine(Sql.Query(db, "insert into sangre_people (name, seats, rate, active, born, extra) values ($1, $2::int, $3::numeric, $4::boolean, $5::date, $6::jsonb) returning id, name",
                new[] { names[i], $"{i * 5}", $"{i}.50", i % 2 == 0 ? "true" : "false", $"199{i}-02-03", $"{{\"tags\":[\"t{i}\"],\"n\":{i}}}" }));
        Sql.Query(db, "insert into sangre_people (name) values ($1)", new[] { "Nobody" });

        var rows = Sql.Query(db, "select * from sangre_people where seats >= $1::int or seats is null order by id", new[] { "5" });
        Console.WriteLine(rows);
        Console.WriteLine($"{Json.Count(rows, "")} rows; the first: {Json.Text(rows, "0.name")}, {Json.Number(rows, "0.rate")}, active {Json.Text(rows, "0.active")}, born {Json.Text(rows, "0.born")}, tag {Json.Text(rows, "0.extra.tags.0")}");
        Console.WriteLine($"nothing there is null: seats {Json.Raw(rows, "2.seats")}, extra {Json.Raw(rows, "2.extra")}");
        Console.WriteLine($"inside jsonb: {Sql.Query(db, "select name from sangre_people where extra @> $1::jsonb", new[] { "{\"n\":1}" })}");
        Console.WriteLine($"a count and a sum: {Sql.Query(db, "select count(*) people, sum(seats) seats, avg(rate)::float8 rate from sangre_people", none)}");
        Console.WriteLine($"an update: {Sql.Query(db, "update sangre_people set seats = seats + 1 where seats is not null returning id, seats", none)}");
        Console.WriteLine($"a delete that returns nothing: {Sql.Query(db, "delete from sangre_people where name = $1", new[] { "Nobody" })}");

        // What goes wrong comes back as text, and the program goes on.
        var (broken, a) = Sql.Ask(db, "select * from no_such_table", none);
        var (twice, b) = Sql.Ask(db, "insert into sangre_people (id, name) values (1, 'again')", none);
        var (noName, c) = Sql.Ask(db, "insert into sangre_people (seats) values (1)", none);
        var (unreachable, d) = Sql.Ask("postgres://nobody@127.0.0.1:1/none", "select 1", none);
        Console.WriteLine($"no such table: {broken}{a}");
        Console.WriteLine($"a number used twice: {twice.Substring(0, 5)}{b}; a name left out: {noName.Substring(0, 5)}{c}; a server that is not there: {unreachable}{d}");
        // A value is never part of the statement, so text that looks like SQL stays text.
        Console.WriteLine($"injection is only a name: {Sql.Query(db, "select count(*) n from sangre_people where name = $1", new[] { "x'; drop table sangre_people; --" })}; still there: {Sql.Query(db, "select count(*) n from sangre_people", none)}");
        Sql.Query(db, "drop table sangre_people", none);
    }
}
