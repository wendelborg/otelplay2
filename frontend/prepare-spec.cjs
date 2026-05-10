// Fetch the backend OpenAPI spec and normalize OpenAPI 3.1 forms that
// orval's Zod generator (and Zod v4) don't handle:
//
//  1. Multi-type nullable (`type: ["null", T]`) → `type: T, nullable: true`
//  2. .NET's int-or-string multi-type for big integers
//     (`type: ["integer", "string"]`) → `type: "integer"` (drop the string
//     fallback since the frontend uses JS numbers)
//  3. `pattern` on numeric types → dropped (Zod 4 has no `.regex()` on
//     ZodNumber, and the patterns .NET emits just enforce the integer
//     shape that the type already guarantees)
//
// Output is written to ./openapi.json for orval to consume. Delete or
// trim once orval / Zod handle these natively.
const fs = require('fs');
const path = require('path');

const SPEC_URL = process.env.OPENAPI_URL || 'http://localhost:5095/openapi/v1.json';
const OUT_PATH = path.resolve(__dirname, 'openapi.json');

function fixupSchema(node) {
  if (Array.isArray(node)) {
    node.forEach(fixupSchema);
    return;
  }
  if (!node || typeof node !== 'object') return;

  if (Array.isArray(node.type)) {
    const types = node.type;
    const hasNull = types.includes('null');
    const nonNull = types.filter((t) => t !== 'null');

    let chosen;
    if (nonNull.length === 1) {
      chosen = nonNull[0];
    } else if (nonNull.includes('integer')) {
      chosen = 'integer';
    } else if (nonNull.includes('number')) {
      chosen = 'number';
    } else if (nonNull.length > 0) {
      chosen = nonNull[0];
    }

    if (chosen) {
      node.type = chosen;
      if (hasNull) node.nullable = true;
    }
  }

  if ((node.type === 'integer' || node.type === 'number') && node.pattern) {
    delete node.pattern;
  }

  Object.values(node).forEach(fixupSchema);
}

(async () => {
  const res = await fetch(SPEC_URL);
  if (!res.ok) {
    console.error(`Failed to fetch ${SPEC_URL}: ${res.status} ${res.statusText}`);
    process.exit(1);
  }
  const spec = await res.json();
  fixupSchema(spec);
  fs.writeFileSync(OUT_PATH, JSON.stringify(spec, null, 2));
  console.log(`Wrote normalized spec → ${path.relative(process.cwd(), OUT_PATH)}`);
})();
