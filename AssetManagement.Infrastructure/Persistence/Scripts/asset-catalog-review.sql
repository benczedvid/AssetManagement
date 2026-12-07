/*
    Asset catalog review (AddAssetCatalog migration)

    1. and 2. run BEFORE the migration, on the production database (read-only queries).
       The migration merges names that differ only in letter case or whitespace.
       Anything else ("HP" / "Hewlett-Packard", "Lenovo" / "Lenovo Group") is NOT merged:
       fix those spellings on the assets first, then run the migration.
    3. runs AFTER the migration: assets that could not be linked to a catalog model.
*/

-- 1. Manufacturer spellings, with the spellings that sound alike next to each other.
SELECT
    SOUNDEX(LTRIM(RTRIM(Manufacturer))) AS SoundsLike,
    LTRIM(RTRIM(Manufacturer))          AS Manufacturer,
    COUNT(*)                            AS AssetCount
FROM Assets
GROUP BY LTRIM(RTRIM(Manufacturer))
ORDER BY SoundsLike, Manufacturer;

-- 2. Model spellings per manufacturer and category. A model listed under several categories
--    gets the most frequent one; assets of the other categories stay without a model.
SELECT
    UPPER(LTRIM(RTRIM(Manufacturer))) AS Manufacturer,
    LTRIM(RTRIM(Model))               AS Model,
    AssetType,
    COUNT(*)                          AS AssetCount
FROM Assets
GROUP BY UPPER(LTRIM(RTRIM(Manufacturer))), LTRIM(RTRIM(Model)), AssetType
ORDER BY Manufacturer, Model, AssetType;

-- 3. After the migration: assets without a catalog model. Edit them in the application
--    and pick their type; the form requires one.
SELECT InventoryNumber, AssetName, AssetType, Manufacturer, Model, SerialNumber
FROM Assets
WHERE AssetModelId IS NULL
ORDER BY AssetType, Manufacturer, Model;
