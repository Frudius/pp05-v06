SELECT v.id AS order_id, p.code, l.quantity, v.total
FROM v_order_cost AS v
JOIN order_lines AS l ON l.order_id = v.id
JOIN products AS p ON p.id = l.product_id
WHERE p.code = 'V06-01' AND l.quantity IN (3, 4)
ORDER BY v.id;
