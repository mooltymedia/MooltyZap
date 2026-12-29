UPDATE profiles SET region = CASE region WHEN 'GB' THEN 'US' ELSE 'WORLD' END
WHERE region NOT IN ('WORLD', 'FR', 'US');
