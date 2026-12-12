ps_3_0
def c2, -0.5, 1, -2, 3
dcl_texcoord v0.xy
dcl_texcoord1 v1.x
add r0.xy, c2.xx, v0.xy
frc r0.xy, r0.xy
add r0.xy, r0.xy, c2.xx
dsx r0.zw, v0.xy
dsy r1.xy, v0.xy
add r0.zw, r0_abs.zw, r1_abs.xy
rcp r1.x, r0.z
rcp r1.y, r0.w
mul r0.xy, r0_abs.xy, r1.xy
min r1.x, r0.y, r0.x
add_sat r0.x, r1.x, -c0.x
add r0.x, -r0.x, c2.y
mul oC0.xyz, r0.xxx, c1.xyz
dsx r0.x, v1.x
dsy r0.y, v1.x
add r0.x, r0_abs.y, r0_abs.x
add r0.y, r0.x, r0.x
add r0.x, r0.x, v1.x
rcp r0.y, r0.y
mul_sat r0.x, r0.y, r0.x
mad r0.y, r0.x, c2.z, c2.w
mul r0.x, r0.x, r0.x
mul r0.x, r0.x, r0.y
mul oC0.w, r0.x, c1.w
