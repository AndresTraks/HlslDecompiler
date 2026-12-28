vs_3_0
def c16, 0, 1, 2, 3
dcl_position v0
dcl_normal v1
dcl_position o0
dcl_color o1.xyz
mov r0.w, c16.z
dp3 r1.x, v1.xyz, c12.xyz
dp3 r1.y, v1.xyz, c13.xyz
dp3 r1.z, v1.xyz, c14.xyz
nrm r2.xyz, r1.xyz
dp4 r1.x, v0, c12
dp4 r1.y, v0, c13
dp4 r1.z, v0, c14
add r3.xyz, -r1.xyz, c4.xyz
dp3 r2.w, r3.xyz, r3.xyz
rsq r3.w, r2.w
add r2.w, r2.w, c16.y
rcp r2.w, r2.w
mul r3.xyz, r3.www, r3.xyz
dp3_sat r3.x, r2.xyz, r3.xyz
mul r3.xyz, r3.xxx, c8.xyz
mul r3.xyz, r2.www, r3.xyz
mov r4.x, c16.x
slt r4.w, r4.x, c15.x
mul r4.xyz, r3.xyz, r4.www
add r3.xyz, -r1.xyz, c5.xyz
dp3 r2.w, r3.xyz, r3.xyz
rsq r3.w, r2.w
add r2.w, r2.w, c16.y
rcp r2.w, r2.w
mul r3.xyz, r3.www, r3.xyz
dp3_sat r3.x, r2.xyz, r3.xyz
mul r3.xyz, r3.xxx, c9.xyz
mad r0.xyz, r3.xyz, r2.www, r4.xyz
slt r2.w, r4.w, c15.x
lrp r3, r2.w, r0, r4
add r0.xyz, -r1.xyz, c6.xyz
dp3 r0.w, r0.xyz, r0.xyz
rsq r4.x, r0.w
add r0.w, r0.w, c16.y
rcp r0.w, r0.w
mul r0.xyz, r0.xyz, r4.xxx
dp3_sat r0.x, r2.xyz, r0.xyz
mul r0.xyz, r0.xxx, c10.xyz
mad r0.xyz, r0.xyz, r0.www, r3.xyz
mov r0.w, c16.w
slt r4.x, r3.w, c15.x
mul r2.w, r2.w, r4.x
lrp r4, r2.w, r0, r3
slt r0.x, r4.w, c15.x
mul r0.x, r0.x, r2.w
add r0.yzw, -r1.xyz, c7.xyz
dp3 r2.w, r0.yzw, r0.yzw
rsq r3.x, r2.w
add r2.w, r2.w, c16.y
rcp r2.w, r2.w
mul r0.yzw, r0.yzw, r3.xxx
dp3_sat r0.y, r2.xyz, r0.yzw
mul r0.yzw, r0.yyy, c11.xyz
mul r0.yzw, r2.www, r0.yzw
mad o1.xyz, r0.xxx, r0.yzw, r4.xyz
mov r1.w, c16.y
dp4 o0.x, r1, c0
dp4 o0.y, r1, c1
dp4 o0.z, r1, c2
dp4 o0.w, r1, c3
