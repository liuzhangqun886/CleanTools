-- Migration 004: Cleanup Redundant Tables and Obsolete Records
-- Date: 2025-12-28
-- Description: 
--   1. Drop redundant tables (PluginConfigurations, PluginRegistry)
--   2. Delete obsolete plugin state records (old plugin IDs)
--   3. Update database version

-- Start transaction for safety
BEGIN TRANSACTION;

-- ============================================
-- Part 1: Drop Redundant Tables
-- ============================================

-- Drop PluginConfigurations (duplicate of PluginConfigs)
DROP TABLE IF EXISTS PluginConfigurations;

-- Drop PluginRegistry (overlaps with PluginStates)
DROP TABLE IF EXISTS PluginRegistry;

-- ============================================
-- Part 2: Delete Obsolete Plugin State Records
-- ============================================

-- Delete old Chrome plugin record (merged into browser plugin)
DELETE FROM PluginStates WHERE PluginId = 'com.cleantools.builtin.chrome';

-- Delete old Edge plugin record (merged into browser plugin)
DELETE FROM PluginStates WHERE PluginId = 'com.cleantools.builtin.edge';

-- Delete old Windows Temp plugin record (merged into windows plugin)
DELETE FROM PluginStates WHERE PluginId = 'com.cleantools.builtin.windowstemp';

-- Delete old Prefetch plugin record (merged into windows plugin)
DELETE FROM PluginStates WHERE PluginId = 'com.cleantools.builtin.prefetch';

-- Delete old Thumbnail Cache plugin record (merged into windows plugin)
DELETE FROM PluginStates WHERE PluginId = 'com.cleantools.builtin.thumbnailcache';

-- Delete old Windows Logs plugin record (merged into windows plugin)
DELETE FROM PluginStates WHERE PluginId = 'com.cleantools.builtin.windowslogs';

-- ============================================
-- Part 3: Update Database Version
-- ============================================

-- Mark previous version as not current
UPDATE DatabaseVersion SET IsCurrent = 0 WHERE IsCurrent = 1;

-- Insert new version record
INSERT INTO DatabaseVersion (Version, Description, AppliedAt, IsCurrent)
VALUES ('1.0.4', 'Cleanup redundant tables and obsolete plugin records', datetime('now'), 1);

-- Commit transaction
COMMIT;

-- ============================================
-- Verification Queries (for manual check)
-- ============================================
-- SELECT name FROM sqlite_master WHERE type='table' AND name IN ('PluginConfigurations', 'PluginRegistry');
-- SELECT * FROM PluginStates WHERE PluginId LIKE '%chrome%' OR PluginId LIKE '%edge%' OR PluginId LIKE '%windowstemp%';
-- SELECT * FROM DatabaseVersion ORDER BY AppliedAt DESC LIMIT 1;
