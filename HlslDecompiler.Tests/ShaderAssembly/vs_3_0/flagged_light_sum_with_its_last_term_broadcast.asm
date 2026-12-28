vs_3_0
def c12, 0, 2, 3, 1
dcl_position v0
dcl_normal v1
dcl_position o0
dcl_color o1
dcl_color1 o2
mov r0.x, c12.x
slt r0.x, r0.x, c11.x
slt r0.y, r0.x, c11.x
lrp r1.x, r0.y, c12.y, r0.x
slt r0.z, r1.x, c11.x
mul r0.z, r0.z, r0.y
lrp r2.x, r0.z, c12.z, r1.x
slt r0.w, r2.x, c11.x
mul r0.w, r0.w, r0.z
dp3 r1.x, v1.xyz, c8.xyz
dp3 r1.y, v1.xyz, c9.xyz
dp3 r1.z, v1.xyz, c10.xyz
nrm r2.xyz, r1.xyz
dp4 r1.x, v0, c8
dp4 r1.y, v0, c9
dp4 r1.z, v0, c10
add r3.xyz, -r1.xyz, c5.xyz
nrm r4.xyz, r3.xyz
dp3_sat r2.w, r2.xyz, r4.xyz
mul r0.y, r0.y, r2.w
add r3.xyz, -r1.xyz, c4.xyz
nrm r4.xyz, r3.xyz
dp3_sat r2.w, r2.xyz, r4.xyz
mad r0.x, r0.x, r2.w, r0.y
add r3.xyz, -r1.xyz, c6.xyz
nrm r4.xyz, r3.xyz
dp3_sat r0.y, r2.xyz, r4.xyz
mad r0.x, r0.z, r0.y, r0.x
add r3.xyz, -r1.xyz, c7.xyz
nrm r4.xyz, r3.xyz
dp3_sat r0.y, r2.xyz, r4.xyz
mad o1, r0.w, r0.y, r0.x
mov r1.w, c12.w
dp4 o0.x, r1, c0
dp4 o0.y, r1, c1
dp4 o0.z, r1, c2
dp4 o0.w, r1, c3
mov o2, c12.x
