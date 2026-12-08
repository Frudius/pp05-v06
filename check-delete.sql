SELECT
    (SELECT COUNT(*) FROM orders WHERE id = 3) AS order_count,
    (SELECT COUNT(*) FROM order_lines WHERE order_id = 3) AS line_count,
    (SELECT total FROM v_order_cost WHERE id = 3) AS total;
