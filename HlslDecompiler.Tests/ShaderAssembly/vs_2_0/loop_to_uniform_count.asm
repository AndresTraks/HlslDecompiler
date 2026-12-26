vs_2_0
def c15, 0, 1, 2, 3
dcl_position v0
dcl_normal v1
dp4 oPos.x, v0, c0
dp4 oPos.y, v0, c1
dp4 oPos.w, v0, c3
dp3 r0.x, v1.xyz, c6.xyz
max r0.x, r0.x, c15.x
min r0.x, r0.x, c15.y
mul r0, r0.x, c10
dp3 r1.x, v1.xyz, c4.xyz
max r1.x, r1.x, c15.x
min r1.x, r1.x, c15.y
mul r1, r1.x, c8
dp3 r2.x, v1.xyz, c5.xyz
max r2.x, r2.x, c15.x
min r2.x, r2.x, c15.y
mul r2, r2.x, c9
mov r3.xy, c15.xy
slt r3.x, r3.x, c12.x
slt r3.z, r3.x, c12.x
mul r2, r2, r3.z
mad r1, r3.x, r1, r2
lrp r2.x, r3.z, c15.z, r3.x
slt r2.y, r2.x, c12.x
mul r2.y, r2.y, r3.z
mad r0, r2.y, r0, r1
dp3 r1.x, v1.xyz, c7.xyz
max r1.x, r1.x, c15.x
min r1.x, r1.x, c15.y
mul r1, r1.x, c11
lrp r3.x, r2.y, c15.w, r2.x
slt r2.x, r3.x, c12.x
mul r2.x, r2.x, r2.y
mad oD0, r2.x, r1, r0
dp4 r0.x, v0, c2
add r0.y, -r0.x, c14.y
mov oPos.z, r0.x
mul r0.x, r0.y, c14.x
max r0.x, r0.x, c15.x
min r0.x, r0.x, c15.y
add r0.x, r0.x, -c15.y
mad oFog, c13.x, r0.x, r3.y
