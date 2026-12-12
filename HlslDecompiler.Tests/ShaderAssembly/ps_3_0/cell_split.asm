ps_3_0
def c1, -0.5, 0, 0.5, 1
def c2, 0, 0, 1, -1
dcl_texcoord v0.xy
dcl_color v1.xyz
add r0.xy, c1.xx, v0.xy
mul r0.xy, r0.xy, c0.xx
frc r0.zw, r0.xy
add r1.xy, r0.xy, -r0.zw
cmp r2.xyz, r0.xyx, c2.xxy, c2.zzw
cmp r0.zw, -r0.zw, c1.yy, r2.xy
add r0.zw, r0.zw, r1.xy
add r0.z, r0.w, r0.z
mul r0.z, r0.z, c1.z
frc r0.z, r0.z
add r0.z, r0.z, r0.z
mul oC0.xyz, r0.zzz, v1.xyz
mul r0.yz, r0.xy, c1.zz
frc r1.xy, r0.yz
add r0.yz, r0.yz, -r1.xy
cmp r1.xy, -r1.xy, c1.yy, r2.xy
add r0.yz, r0.yz, r1.xy
mad r0.y, r0.x, c1.z, -r0.y
mul r0.y, r0.z, r0.y
cmp r0.x, -r0.x, c1.y, c1.w
add r0.x, r2.z, r0.x
mul oC0.w, r0.x, r0.y
