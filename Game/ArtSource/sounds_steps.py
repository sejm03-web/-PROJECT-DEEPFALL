# Footsteps (0.14.1). Run by sounds.py.
STEP = -21


def boot(n):
    """The weight behind a boot."""
    return thump(82 + 5 * (n % 4), 0.13)


stone = [f'Fantozzi-Stone{s}{n}' for s in 'LR' for n in (1, 2, 3)]
sand = [f'Fantozzi-Sand{s}{n}' for s in 'LR' for n in (1, 2, 3)]
gravel = [f'Corsica_S-Walking_on_snow_covered_gravel_{n:02d}' for n in (1, 3, 7, 11, 15, 17, 18)]
bones = [str(n) for n in range(10)]

save('StepStone', [mix((piece(s, 0.3, 1.08, high=7500), -20, 0), (boot(i), -25, 0.006)) for i, s in enumerate(stone)], STEP)
wood = ['sfx100v2_footstep_wood_01', 'sfx100v2_footstep_wood_02', 'sfx100v2_footstep_wood_04', 'wood01', 'wood02', 'wood03']
save('StepWood', [mix((piece(s, 0.32, high=6500), -20, 0), (thump(118 + 9 * (i % 3), 0.16, 0.8), -25, 0.004)) for i, s in enumerate(wood)], STEP)
save('StepMud', [mix((piece(s, 0.36, 1.1, high=6000), -20, 0), (piece(sand[i % 6], 0.25, 1.3, high=2500), -26, 0), (boot(i), -26, 0.01))
                 for i, s in enumerate(['mud_05', 'mud_06', 'mud_08', 'mud_10', 'mud_13', 'mud_14'])], STEP)
save('StepRubble', [mix((piece(s, 0.38, 0.95, low=130, high=8000), -20, 0), (piece(stone[i % 6], 0.25, high=5000), -25, 0.01), (boot(i), -26, 0.01))
                    for i, s in enumerate(gravel)], STEP)
save('StepMetal', [mix((piece(s, 0.14, 1.2), -20, 0), (piece(r, 0.45, 1.25, low=200, high=6000), -27, 0.004), (boot(i), -26, 0))
                   for i, (s, r) in enumerate(zip(['metal_steps_04', 'metal_steps_07', 'metal_steps_16', 'metal_steps_23', 'metal_steps_10'],
                                                  ['bfh1_metal_hit_02', 'bfh1_metal_hit_04', 'bfh1_metal_hit_05', 'bfh1_metal_hit_06', 'bfh1_metal_hit_02']))], STEP + 1)
save('StepWater', [mix((piece(a, 0.5, 1.1, high=7500), -20, 0), (piece(b, 0.4, 1.15, high=5000), -24, 0.03), (boot(i), -28, 0.02))
                   for i, (a, b) in enumerate([('splash_09', 'sfx100v2_footstep_wet_01'), ('splash_10', 'sfx100v2_footstep_wet_02'), ('splash_06', 'sfx100v2_footstep_wet_03'),
                                               ('splash_12', 'sfx100v2_footstep_wet_01'), ('splash_02', 'sfx100v2_footstep_wet_02')])], STEP + 1)

# What is worn. Played well under the step itself.
save('GearLeather', [piece(n, 0.26, by, low=250, high=5500) for n, by in (('armor-light', 1.0), ('armor-light', 1.2), ('cloth-heavy', 0.9), ('cloth', 0.95), ('cloth-heavy', 1.1))], STEP)
save('GearMail', [mix((piece(a, 0.3, by, low=500, high=9500), -20, 0), (piece(b, 0.2, 1.05, low=700, high=9000), -27, 0.04))
                  for a, b, by in (('chainmail1', 'chain_01', 1.05), ('chainmail2', 'chain_02', 1.0), ('chainmail1', 'chain_03', 1.2), ('chainmail2', 'chain_01', 1.15), ('chain_02', 'chainmail1', 1.1))], STEP)

# Enemies' feet: heard with the floor beneath them.
save('TreadDrag', [mix((piece(s, 0.42, 1.55, low=90, high=3800), -21, 0.05), (piece(stone[i % 6], 0.2, 1.3, high=3000), -24, 0)) for i, s in enumerate(sand)], STEP)
save('TreadBare', [mix((piece(t, 0.12, by, high=4000), -21, 0), (piece(sand[i], 0.2, 0.9, low=300, high=5000), -26, 0.01))
                   for i, (t, by) in enumerate((('thwack-02', 0.9), ('thwack-03', 1.1), ('thwack-02', 1.1), ('thwack-03', 1.3), ('mud_24', 1.0)))], STEP)
save('TreadWet', [mix((piece(a, 0.45, 1.25, high=5500), -20, 0), (piece(b, 0.3, 1.2, high=4500), -25, 0.06))
                  for a, b in (('mud_04', 'slime_01'), ('mud_13', 'slime_05'), ('mud_16', 'slime_07'), ('mud_12', 'slime_12'), ('mud_09', 'slime_10'))], STEP)
save('TreadHeavy', [mix((thump(54 + 4 * i, 0.32), -19, 0), (piece(stone[i], 0.34, 1.75, high=3500), -21, 0), (piece('bfh1_rock_falling_0' + str(i + 1), 0.3, 1.2, high=3500), -33, 0.06))
                    for i in range(5)], STEP + 2)
save('TreadBone', [mix((piece(a, 0.1, 1.15), -20, 0), (piece(b, 0.1, 1.35), -25, 0.055), (piece(stone[i % 6], 0.18, 0.9, low=300), -27, 0))
                   for i, (a, b) in enumerate(zip(bones[:6], bones[4:]))], STEP)
save('TreadClaws', [mix((piece(a, 0.06, 0.8, low=900), -21, 0), (piece(b, 0.06, 0.72, low=900), -23, 0.028), (piece(sand[i % 6], 0.12, 0.85, low=400), -27, 0))
                    for i, (a, b) in enumerate(zip(bones[3:9], bones[1:7]))], STEP)
save('TreadPlate', [mix((piece(m, 0.16, 1.45), -20, 0), (piece(c, 0.35, 1.2, low=350, high=7500), -24, 0.03), (thump(62 + 3 * i, 0.26), -22, 0))
                    for i, (m, c) in enumerate(zip(['metal_steps_09', 'metal_steps_17', 'metal_steps_21', 'metal_steps_24', 'metal_steps_25'], ['chainmail1', 'chainmail2', 'chain_03', 'chainmail1', 'chain_01']))], STEP + 2)
save('TreadLegs', [mix(*[(piece(bones[(i + k * 3) % 10], 0.05, 0.95 + 0.1 * k, high=6500), -21 - 2 * k, 0.034 * k + 0.006 * (i % 3)) for k in range(3)], (piece('slime_12', 0.12, 1.1), -30, 0))
                   for i in range(5)], STEP)
save('Land', [mix((piece(stone[i], 0.35, 1.35, high=5000), -18, 0), (thump(66 + 5 * i, 0.24), -17, 0), (piece('armor-light', 0.3, 1.1, low=250), -26, 0.02)) for i in range(4)], STEP + 5)
save('Jump', [mix((piece(sand[i], 0.25, 1.0, high=5000), -21, 0), (piece('cloth', 0.25, 1.0 + 0.1 * i, low=250), -23, 0)) for i in range(3)], STEP)
