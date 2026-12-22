# SANAA data (schemas v0.1, to be validated with the AI member)

All data is fictional. Files are UTF-8 with LF line endings.

## catalogue/products.json (array of products)

| Field | Type | Rule |
|---|---|---|
| id | string (UUID v4) | unique, never changes; used by database and AI index |
| code | string | unique: TAB-001 (side table), ETA-001 (shelf), TBR-001 (stool) |
| name | string | required, unique |
| category | string | side_table, shelf, stool |
| description | string | required, French |
| material | string | pin, hêtre, chêne, noyer, cèdre, contreplaqué |
| finish | string | brut, vernis naturel, huilé, peint |
| dimensions_cm | object | width, depth, height: numbers, > 0 and <= 300 |
| is_fictional | boolean | always true |

## evaluation/queries.json (array of queries)

| Field | Type | Rule |
|---|---|---|
| id | string | unique: Q001 to Q100 |
| text | string | required, French, unique |
| paraphrase_group | string | G001...; paraphrases share the same group |
| split | string or null | dev, validation, test; null until SN-5 |

## evaluation/annotations/annotator_<letter>.csv

Columns: query_id, product_code, relevance.

- 2 = relevant, 1 = partially relevant. A pair that is not listed counts as 0.
- Proposed for Recall@5: levels 1 and 2 count as relevant.
- Each query has 1 to 5 relevant products.
- Each annotator works alone, without reading the other file.
