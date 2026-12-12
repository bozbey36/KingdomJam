# Joint positions (metres) for the Aeronaut, read off the grid renders. Character faces -Y, its right is -X.
J = {
    "Hips": (0.0, 0.0, 0.80),
    "Spine": (0.0, 0.0, 0.99),
    "Chest": (0.0, 0.01, 1.25),
    "Neck": (0.01, -0.04, 1.48),
    "Head": (0.02, -0.10, 1.58),
    "HeadEnd": (0.03, -0.12, 1.88),
    "R_Shoulder": (-0.06, 0.0, 1.44),
    "R_UpperArm": (-0.20, -0.02, 1.46),
    "R_LowerArm": (-0.31, -0.08, 1.21),
    "R_Hand": (-0.05, -0.28, 1.13),
    "R_HandEnd": (0.01, -0.32, 1.11),
    "L_Shoulder": (0.06, 0.0, 1.44),
    "L_UpperArm": (0.19, -0.02, 1.45),
    "L_LowerArm": (0.31, 0.05, 1.23),
    "L_Hand": (0.22, -0.15, 1.28),
    "L_HandEnd": (0.17, -0.22, 1.22),
    "R_UpperLeg": (-0.10, 0.0, 0.77),
    "R_LowerLeg": (-0.17, -0.05, 0.52),
    "R_Foot": (-0.19, 0.03, 0.12),
    "R_Toes": (-0.20, -0.18, 0.03),
    "L_UpperLeg": (0.09, 0.0, 0.77),
    "L_LowerLeg": (0.15, -0.05, 0.53),
    "L_Foot": (0.18, 0.03, 0.12),
    "L_Toes": (0.20, -0.18, 0.03),
}
# bone name -> (head joint, tail joint, parent)
BONES = [
    ("Hips", "Hips", "Spine", None),
    ("Spine", "Spine", "Chest", "Hips"),
    ("Chest", "Chest", "Neck", "Spine"),
    ("Neck", "Neck", "Head", "Chest"),
    ("Head", "Head", "HeadEnd", "Neck"),
]
for side, s in (("Right", "R_"), ("Left", "L_")):
    BONES += [
        (side + "Shoulder", s + "Shoulder", s + "UpperArm", "Chest"),
        (side + "UpperArm", s + "UpperArm", s + "LowerArm", side + "Shoulder"),
        (side + "LowerArm", s + "LowerArm", s + "Hand", side + "UpperArm"),
        (side + "Hand", s + "Hand", s + "HandEnd", side + "LowerArm"),
        (side + "UpperLeg", s + "UpperLeg", s + "LowerLeg", "Hips"),
        (side + "LowerLeg", s + "LowerLeg", s + "Foot", side + "UpperLeg"),
        (side + "Foot", s + "Foot", s + "Toes", side + "LowerLeg"),
    ]
