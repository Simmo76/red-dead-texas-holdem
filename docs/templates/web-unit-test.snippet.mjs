// tools/<feature>.test.mjs — pure logic from wwwroot/js/<feature>.js
import assert from 'node:assert/strict';
import { someExportedFn } from '../Web/CinematicPoker.Web/wwwroot/js/<feature>.js';

assert.equal(someExportedFn(input), expected);
console.log('<feature>.test.mjs: ok');