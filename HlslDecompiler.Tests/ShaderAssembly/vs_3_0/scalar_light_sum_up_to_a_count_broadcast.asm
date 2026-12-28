vs_3_0
def c12, 0, 2, 3, 1
dcl_position v0
dcl_normal v1
dcl_position o0
dcl_color o1
dcl_color1 o2
mov r0.yw, c12.yz
mov r1.x, c12.x
slt r1.y, r1.x, c11.x
dp3 r2.x, v1.xyz, c8.xyz
dp3 r2.y, v1.xyz, c9.xyz
dp3 r2.z, v1.xyz, c10.xyz
nrm r3.xyz, r2.xyz
dp4 r2.x, v0, c8
dp4 r2.y, v0, c9
dp4 r2.z, v0, c10
add r4.xyz, -r2.xyz, c5.xyz
nrm r5.xyz, r4.xyz
dp3_sat r1.z, r3.xyz, r5.xyz
add r4.xyz, -r2.xyz, c4.xyz
nrm r5.xyz, r4.xyz
dp3_sat r1.w, r3.xyz, r5.xyz
mad r0.x, r1.y, r1.w, r1.z
mul r1.x, r1.w, r1.y
slt r1.z, r1.y, c11.x
lrp r4.xy, r1.zz, r0.xy, r1.xy
add r1.xyw, -r2.xyz, c6.xyz
nrm r5.xyz, r1.xyw
dp3_sat r0.x, r3.xyz, r5.xyz
add r0.z, r0.x, r4.x
slt r0.x, r4.y, c11.x
mul r0.x, r0.x, r1.z
lrp r1.xy, r0.xx, r0.zw, r4.xy
slt r0.y, r1.y, c11.x
mul r0.x, r0.y, r0.x
add r0.yzw, -r2.xyz, c7.xyz
nrm r4.xyz, r0.yzw
dp3_sat r0.y, r3.xyz, r4.xyz
mad o1, r0.x, r0.y, r1.x
mov r2.w, c12.w
dp4 o0.x, r2, c0
dp4 o0.y, r2, c1
dp4 o0.z, r2, c2
dp4 o0.w, r2, c3
mov o2, c12.x
