import { describe, expect, it } from 'vitest';
import { validateNotEmptyAndLength } from './validator';

describe('validateNotEmptyAndLength', () => {
    it('rejects blank input', () => {
        expect(validateNotEmptyAndLength('   ').isValid).toBe(false);
    });

    it('accepts 50 characters and rejects 51', () => {
        expect(validateNotEmptyAndLength('a'.repeat(50)).isValid).toBe(true);
        expect(validateNotEmptyAndLength('a'.repeat(51)).isValid).toBe(false);
    });
});
