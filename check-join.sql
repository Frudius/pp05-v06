SELECT
    COUNT(*) AS joined_rows,
    SUM(n.norm * m.price + k.hours * o.rate_hour) AS wrong_unit_cost,
    (SELECT material_cost + operation_cost
     FROM v_product_cost WHERE id = 1) AS correct_unit_cost
FROM material_norms AS n
JOIN materials AS m ON m.id = n.material_id
JOIN operation_norms AS k ON k.product_id = n.product_id
JOIN operations AS o ON o.id = k.operation_id
WHERE n.product_id = 1;
