SELECT
    (SELECT COUNT(*) FROM orders) AS orders_count,
    (SELECT COUNT(*) FROM order_lines) AS lines_count,
    (SELECT COUNT(*) FROM order_audit) AS audit_count;
