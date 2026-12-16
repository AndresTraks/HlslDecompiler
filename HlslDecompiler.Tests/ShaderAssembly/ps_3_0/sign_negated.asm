ps_3_0
def c0, 0, 1, 0, -1
dcl_texcoord v0
cmp r0, v0, c0.x, c0.y
cmp r1, -v0, c0.z, c0.w
add r0, r0, r1
add oC0, r0, v0
