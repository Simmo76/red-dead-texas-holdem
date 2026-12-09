// After upload, VALID builds must be assigned to Internal Testing groups
// so TestFlight offers Update without a manual App Store Connect click.
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import assert from 'node:assert/strict';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const notes = readFileSync(join(root, 'tools/appstore/testflight_notes.py'), 'utf8');
const fastfile = readFileSync(join(root, 'Mobile/ios-wrapper/fastlane/Fastfile'), 'utf8');
const readme = readFileSync(join(root, 'Mobile/ios-wrapper/README.md'), 'utf8');

assert(
  notes.includes('def distribute_to_internal_groups'),
  'testflight_notes.py: distributes VALID builds to Internal groups',
);
assert(
  notes.includes('buildBetaDetail')
    && notes.includes('MISSING_EXPORT_COMPLIANCE')
    && notes.includes('usesNonExemptEncryption'),
  'testflight_notes.py: clears export-compliance gate when ASC blocks Internal',
);
assert(
  notes.includes('/relationships/betaGroups')
    && notes.includes('/relationships/builds'),
  'testflight_notes.py: tries both build↔group relationship directions',
);
assert(
  notes.includes('isInternalGroup')
    && notes.includes('fields[betaGroups]=name,isInternalGroup'),
  'testflight_notes.py: loads beta groups and filters Internal client-side',
);
assert(
  !notes.includes('filter[isInternalGroup]=true'),
  'testflight_notes.py: must not use illegal ASC filter[isInternalGroup]',
);
assert(
  notes.includes('distribute_to_internal_groups(build, bearer)'),
  'testflight_notes.py: runs distribute after posting What to Test',
);
assert(
  fastfile.includes('TESTFLIGHT_GROUPS'),
  'Fastfile: optional TESTFLIGHT_GROUPS for Fastlane-side distribute',
);
assert(
  /assigns the build to\s+every\s+\*\*Internal Testing\*\*/.test(readme)
    || readme.includes('Internal Testing'),
  'README: documents automatic Internal Testing assignment',
);

console.log('testflight-internal-distribute: ok');
