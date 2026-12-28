vs_3_0
def c13, 0, 2, 3, 1
dcl_position v0
dcl_normal v1
dcl_position o0
dcl_color o1
dcl_color1 o2
mov r0.w, c13.w
dp4 r0.x, v0, c8
dp4 r0.y, v0, c9
dp4 r0.z, v0, c10
dp4 o0.x, r0, c0
dp4 o0.y, r0, c1
dp4 o0.z, r0, c2
dp4 o0.w, r0, c3
dp3 r1.x, v1.xyz, c8.xyz
dp3 r1.y, v1.xyz, c9.xyz
dp3 r1.z, v1.xyz, c10.xyz
nrm r2.xyz, r1.xyz
add r1.xyz, -r0.xyz, c5.xyz
nrm r3.xyz, r1.xyz
dp3_sat r0.w, r2.xyz, r3.xyz
add r1.xyz, -r0.xyz, c4.xyz
nrm r3.xyz, r1.xyz
dp3_sat r1.x, r2.xyz, r3.xyz
mov r3.x, c13.x
slt r3.y, r3.x, c11.x
mad r4.x, r3.y, r1.x, r0.w
mul r3.x, r1.x, r3.y
mov r4.yw, c13.yz
slt r0.w, r3.y, c11.x
lrp r1.xy, r0.ww, r4.xy, r3.xy
add r3.xyz, -r0.xyz, c6.xyz
add r0.xyz, -r0.xyz, c7.xyz
nrm r5.xyz, r0.xyz
dp3_sat r0.x, r2.xyz, r5.xyz
nrm r5.xyz, r3.xyz
dp3_sat r0.y, r2.xyz, r5.xyz
add r4.z, r0.y, r1.x
slt r0.y, r1.y, c11.x
mul r0.y, r0.y, r0.w
lrp r2.xy, r0.yy, r4.zw, r1.xy
slt r0.z, r2.y, c11.x
mul r0.y, r0.z, r0.y
mad r0, r0.y, r0.x, r2.x
mul o2, r0.w, c12.x
mov o1, r0
