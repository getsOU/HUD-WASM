import {readFileSync, existsSync} from 'node:fs';
import path from 'node:path';
const local = JSON.parse(readFileSync(new URL('../../.config/hud-sdk-local.json', import.meta.url), 'utf8'));
export const sdkToolPath = path.resolve(local.toolPath);
if (!existsSync(sdkToolPath)) throw new Error('Extract the matching local SDK tool before browser tests.');
export const sdkVersion = local.sdkVersion;
