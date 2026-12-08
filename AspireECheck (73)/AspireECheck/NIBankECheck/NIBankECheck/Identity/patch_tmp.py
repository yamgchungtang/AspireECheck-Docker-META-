import sys

path = sys.argv[1]
with open(path, encoding='utf-8') as f:
    lines = f.readlines()

before_text = ''.join(lines)
before_braces = (before_text.count('{'), before_text.count('}'))
before_parens = (before_text.count('('), before_text.count(')'))

# --- 1) insert Fluent config just before "#endregion CheckDBEx ... mapping" ---
region_end_idx = None
for i, line in enumerate(lines):
    if line.strip().startswith('#endregion') and 'CheckDBEx' in line:
        region_end_idx = i
        break
assert region_end_idx is not None, "could not find '#endregion CheckDBEx ... mapping' line"

fluent_block = """
            // ── PendingIssuanceDB / co-signature staging (multi-signature, strict order) ──
            builder.Entity<NIECheckCommon.Models.ECheckModelsG.PendingIssuanceDB>(entity =>
            {
                entity.Property(e => e.Status).HasConversion<string>();
            });

            builder.Entity<NIECheckCommon.Models.ECheckModelsG.PendingIssuanceSignerDB>(entity =>
            {
                entity.Property(e => e.Status).HasConversion<string>();
            });

            builder.Entity<NIECheckCommon.Models.ECheckModelsG.PendingIssuanceSignerDB>()
                .HasOne(d => d.pendingIssuanceDB)
                .WithMany(p => p.listPendingIssuanceSignerDB)
                .HasForeignKey(d => d.PendingIssuanceDBId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<NIECheckCommon.Models.ECheckModelsG.PendingIssuanceEventDB>()
                .HasOne(d => d.pendingIssuanceDB)
                .WithMany(p => p.listPendingIssuanceEventDB)
                .HasForeignKey(d => d.PendingIssuanceDBId)
                .OnDelete(DeleteBehavior.Cascade);
"""
fluent_lines = [l + '\n' for l in fluent_block.split('\n')][1:-1]  # drop leading/trailing blank artifacts
lines = lines[:region_end_idx] + fluent_lines + lines[region_end_idx:]

# --- 2) insert new DbSet<> lines right after the CheckDBExs DbSet line ---
dbset_idx = None
for i, line in enumerate(lines):
    if 'DbSet<' in line and 'CheckDBExs' in line and 'CheckDBEx>' in line:
        dbset_idx = i
        break
assert dbset_idx is not None, "could not find the CheckDBExs DbSet<> line"

new_dbset_lines = [
    "        public DbSet<NIECheckCommon.Models.ECheckModelsG.PendingIssuanceDB> PendingIssuanceDBs { get; set; } = default!;\n",
    "        public DbSet<NIECheckCommon.Models.ECheckModelsG.PendingIssuanceSignerDB> PendingIssuanceSignerDBs { get; set; } = default!;\n",
    "        public DbSet<NIECheckCommon.Models.ECheckModelsG.PendingIssuanceEventDB> PendingIssuanceEventDBs { get; set; } = default!;\n",
]
lines = lines[:dbset_idx + 1] + new_dbset_lines + lines[dbset_idx + 1:]

after_text = ''.join(lines)
after_braces = (after_text.count('{'), after_text.count('}'))
after_parens = (after_text.count('('), after_text.count(')'))

with open(path, 'w', encoding='utf-8', newline='\r\n') as f:
    f.write(after_text)

print('ok')
print('before braces', before_braces, 'after', after_braces)
print('before parens', before_parens, 'after', after_parens)
print('region_end_idx', region_end_idx, 'dbset_idx', dbset_idx)
