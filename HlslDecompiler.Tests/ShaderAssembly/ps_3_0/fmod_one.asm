ps_3_0
def c0, 1.42857146, 0, 0, 0
dcl_texcoord v0
mul r0, c0.x, v0
frc r0, r0_abs
cmp oC0, v0, r0, -r0
