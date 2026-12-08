using MySqlConnector;

public static class Calculations
{
    public static decimal OrderTotal(MySqlConnection c, int orderId)
    {
        const string sql = """
            SELECT COALESCE(
                ROUND(SUM(l.quantity * (v.material_cost + v.operation_cost)), 2),
                0
            )
            FROM order_lines AS l
            JOIN v_product_cost AS v ON v.id = l.product_id
            WHERE l.order_id = @id
            """;

        using var command = Database.Cmd(c, sql, ("@id", orderId));
        return Convert.ToDecimal(command.ExecuteScalar());
    }
}