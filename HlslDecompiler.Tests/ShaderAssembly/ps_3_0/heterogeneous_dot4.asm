ps_3_0
def c11, 0, 0, 0, 0
dcl_texcoord v0
mov r0.xyz, c3.xyz
dp3 r0.x, r0.xyz, c4.xyz
log r0.x, r0.x
mov r1.xyz, c5.xyz
dp3 r1.x, r1.xyz, c6.xyz
log r0.y, r1.x
mov r1.xyz, c7.xyz
dp3 r1.x, r1.xyz, c8.xyz
log r0.z, r1.x
mov r1.xyz, c9.xyz
dp3 r1.x, r1.xyz, c10.xyz
log r0.w, r1.x
mul r0, r0, c2.x
exp_sat r1.x, r0.x
exp_sat r1.y, r0.y
exp_sat r1.z, r0.z
exp_sat r1.w, r0.w
mul r0, r1, v0
dp4 oC0.x, c0, r0
dp4 oC0.y, c1, r0
mov oC0.zw, c11.xx
