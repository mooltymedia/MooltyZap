UPDATE rounds
SET points = CASE
    WHEN outcome = 'Found' THEN stars * CASE attempts WHEN 1 THEN 100 WHEN 2 THEN 60 ELSE 30 END
    ELSE 0
END;
