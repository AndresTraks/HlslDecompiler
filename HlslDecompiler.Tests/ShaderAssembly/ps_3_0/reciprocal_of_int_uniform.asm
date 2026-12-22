ps_3_0
def c1, 1, 0, 0, 0
dcl_texcoord v0.xy
rcp r0.x, c0.x
mul oC0.xy, r0.xx, v0.xy
mov oC0.z, r0.x
mov oC0.w, c1.x
