# USDA Branded Foods seed data

This folder holds a curated subset of USDA FoodData Central's **Branded Foods**
dataset (https://fdc.nal.usda.gov/download-datasets.html). At seed time the
contents of `branded_foods_curated.csv` are bulk-inserted into the
`GlobalFoodItems` table so the Transformative app's global food picker has
real nutrition data the moment it starts.

The full Branded Foods bundle is ~1.5 GB unzipped (~400k rows) and isn't a
good fit for git. We instead vendor a deduplicated subset (target: 10-20k
rows, ~10-30 MB) produced by the `prepare-usda` CLI.

## How to refresh the snapshot

1.  Download the latest **Branded Foods CSV** ZIP from
    https://fdc.nal.usda.gov/fdc-datasets/ (a file named like
    `FoodData_Central_branded_food_csv_<date>.zip`).
2.  Unzip it anywhere. You'll end up with four files in a directory:
    `food.csv`, `branded_food.csv`, `food_nutrient.csv`, `nutrient.csv`.
3.  Run the prep command:

    ```pwsh
    dotnet run --project OrdinaryGeeksBackend/tools/OrdinaryGeeks.DbMigrator -- `
      prepare-usda `
      --input  C:\path\to\unzipped\usda `
      --output OrdinaryGeeksBackend/data/usda/branded_foods_curated.csv `
      --max    20000
    ```

    The tool streams `food_nutrient.csv` (multi-GB) without loading it into
    memory, projects only the nutrient IDs we care about, dedupes by
    `(name, brand)`, prefers rows with more populated nutrients, and writes
    the curated CSV.
4.  Commit the updated `branded_foods_curated.csv`.

## How to import into the database

There are two equivalent ways — both call the same `UsdaSeederService`.

**Admin endpoint** (preferred for prod, idempotent):

```
POST /api/tlife/admin/global-foods/seed-usda
```

The service reads the vendored CSV from the API's content root
(`data/usda/branded_foods_curated.csv`) and inserts via the
existing dedup-by-`(Name, Brand)` bulk path. Re-running upserts.

**CLI** (preferred locally, runs without the API):

```pwsh
dotnet run --project OrdinaryGeeksBackend/tools/OrdinaryGeeks.DbMigrator -- `
  seed-usda --csv OrdinaryGeeksBackend/data/usda/branded_foods_curated.csv
```

## Curated CSV schema

One row per food. Headers are exactly:

| column | meaning |
|---|---|
| `fdc_id` | USDA FoodData Central id (audit trail; not stored) |
| `name` | Product description (USDA `food.description`, trimmed) |
| `brand` | `brand_owner` or `brand_name`, whichever is non-empty |
| `serving_size` | numeric, per-row serving size |
| `serving_unit` | `g`, `ml`, `oz`, `serving`, etc. |
| `calories` | kcal per serving |
| `total_fat_g`, `saturated_fat_g`, `trans_fat_g`, `poly_fat_g`, `mono_fat_g` | grams per serving |
| `cholesterol_mg`, `sodium_mg` | mg per serving |
| `total_carbs_g`, `fiber_g`, `total_sugars_g`, `added_sugars_g`, `protein_g` | grams per serving |
| `vit_d_pct`, `vit_c_pct`, `vit_b6_pct`, `vit_a_pct`, `vit_b12_pct`, `vit_e_pct`, `vit_k_pct` | % of Daily Value (already converted from raw amounts) |
| `calcium_mg`, `iron_mg`, `potassium_mg`, `magnesium_mg`, `zinc_mg`, `phosphorus_mg` | mg per serving |

Empty cells mean "not reported" — they round-trip as `null` on
`NutritionFacts`. Diet flags (`Vegan`, `GlutenFree`, etc.) aren't derivable
from USDA and are always left at their defaults.
