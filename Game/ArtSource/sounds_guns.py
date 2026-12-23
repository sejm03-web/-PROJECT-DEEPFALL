# Black-powder shots (0.14.2). Run by sounds_combat.py. Modern recordings, slowed and darkened: powder burns slower than they do.
def fired(name, i, seconds, by, low=0, high=22050):
    return blow(name, i, seconds, by, low, high)


save('PistolShot', [shot(fired(n, i, 0.5, 1.18, 90, 12000), fired(b, 0, 0.8, 1.6, 60, 3800), 74, 5.0, 1.3, 100 + k)
                    for k, (n, i, b) in enumerate([('a_34p.wav', 0, 's_11p.wav'), ('a_42p.wav', 0, 's_14p.wav'), ('s_14p.wav', 1, 'a_34p.wav'), ('b_16p.wav', 0, 's_11p.wav')])], -9)
save('MusketShot', [shot(fired(n, i, 0.7, 1.28, 70, 10500), fired(b, 0, 1.1, 1.8, 45, 3200), 60, 3.6, 1.8, 120 + k)
                    for k, (n, i, b) in enumerate([('m_21p.wav', 0, 'i_17p.wav'), ('m_26p.wav', 0, 'i_22p.wav'), ('l_17p.wav', 0, 'm_21p.wav'), ('i_17p.wav', 0, 'm_26p.wav')])], -8)
save('BlunderbussShot', [shot(fired(n, i, 0.8, 1.42, 50, 8500), fired(b, 0, 1.3, 2.0, 40, 2600), 50, 3.0, 2.1, 140 + k)
                         for k, (n, i, b) in enumerate([('k_17p.wav', 0, 'n_30p.wav'), ('n_26p.wav', 0, 'k_22p.wav'), ('k_22p.wav', 0, 'o_17p.wav')])], -7.5)
