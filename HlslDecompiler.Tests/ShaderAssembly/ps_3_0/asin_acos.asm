ps_3_0
def c0, 1.57072878, -2, 3.14159274, 1.57079637
def c1, 1, -0.0187292993, 0.0742610022, -0.212114394
def c2, 0, 1, 0, 0
dcl_texcoord v0
add r0, c1.x, -v0_abs
rsq r0.x, r0.x
rcp r0.x, r0.x
mad r1, v0_abs, c1.y, c1.z
mad r1, r1, v0_abs, c1.w
mad r1, r1, v0_abs, c0.x
mul r0.x, r0.x, r1.x
mad r1.x, r0.x, c0.y, c0.z
cmp r2, v0, c2.x, c2.y
mad r0.x, r1.x, r2.x, r0.x
add oC0.x, -r0.x, c0.w
rsq r0.x, r0.y
rcp r0.x, r0.x
mul r0.x, r0.x, r1.y
mad r0.y, r0.x, c0.y, c0.z
mad oC0.y, r0.y, r2.y, r0.x
rsq r0.x, r0.z
rsq r0.y, r0.w
rcp r0.y, r0.y
rcp r0.x, r0.x
mul r0.xy, r0.xy, r1.zw
mad r0.z, r0.x, c0.y, c0.z
mad r0.x, r0.z, r2.z, r0.x
add oC0.z, -r0.x, c0.w
mad r0.x, r0.y, c0.y, c0.z
mad oC0.w, r0.x, r2.w, r0.y
