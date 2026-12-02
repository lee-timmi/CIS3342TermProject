-- What similar dishes cost on other restaurants' menus: the average, lowest and highest price, and how many items.
-- A dish is "similar" when its name has every word of @DishName (words of 3+ letters, any order),
-- so "chicken parm" matches "Parm Chicken Sandwich". The rep's own restaurant is left out.
CREATE PROCEDURE TP_GetPriceSuggestion
    @DishName VARCHAR(150),
    @RestaurantID INT
AS
BEGIN
    DECLARE @Words TABLE (Word VARCHAR(150));

    INSERT INTO @Words (Word)
    SELECT LTRIM(RTRIM(value))
    FROM STRING_SPLIT(@DishName, ' ')
    WHERE LEN(LTRIM(RTRIM(value))) >= 3;

    -- A short name like "PB" has no 3-letter words, so the whole name is used instead
    IF NOT EXISTS (SELECT 1 FROM @Words)
        INSERT INTO @Words (Word) VALUES (LTRIM(RTRIM(@DishName)));

    SELECT COUNT(*) AS ItemCount,
           AVG(m.Price) AS AvgPrice,
           MIN(m.Price) AS LowPrice,
           MAX(m.Price) AS HighPrice
    FROM TP_MenuItems m
    WHERE m.Price IS NOT NULL
      AND m.RestaurantID <> @RestaurantID
      AND NOT EXISTS (SELECT 1 FROM @Words w
                      WHERE m.ItemName NOT LIKE '%' + w.Word + '%');
END;
GO
