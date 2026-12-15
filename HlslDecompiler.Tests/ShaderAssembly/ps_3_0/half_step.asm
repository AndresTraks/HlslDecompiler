ps_3_0
def c0, 0.5, 1, 0, 0
dcl_texcoord v0.xy
dcl_2d s0
texld_pp r0, v0.xy, s0
add r0.x, -r0.x, c0.x
mov_pp oC0.yzw, r0.yzw
cmp oC0.x, r0.x, c0.y, c0.z
