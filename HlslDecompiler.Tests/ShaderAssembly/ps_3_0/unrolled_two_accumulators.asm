ps_3_0
def c9, 16, 0, 0, 0
dcl_texcoord v0.xyz
dcl_texcoord1 v1.xyz
dcl_texcoord2 v2.xy
dcl_2d s0
add r0.xyz, c8.xyz, -v1.xyz
nrm r1.xyz, r0.xyz
add r0.xyz, c1.xyz, -v1.xyz
nrm r2.xyz, r0.xyz
nrm r0.xyz, v0.xyz
dp3 r0.w, -r2.xyz, r0.xyz
add r0.w, r0.w, r0.w
mad r3.xyz, r0.xyz, -r0.www, -r2.xyz
dp3_sat r0.w, r0.xyz, r2.xyz
mul r2.xyz, r0.www, c5.xyz
dp3_sat r0.w, r3.xyz, r1.xyz
pow r1.w, r0.w, c9.x
mul r3.xyz, r1.www, c5.xyz
add r4.xyz, c0.xyz, -v1.xyz
nrm r5.xyz, r4.xyz
dp3 r0.w, -r5.xyz, r0.xyz
add r0.w, r0.w, r0.w
mad r4.xyz, r0.xyz, -r0.www, -r5.xyz
dp3_sat r0.w, r0.xyz, r5.xyz
mad r2.xyz, c4.xyz, r0.www, r2.xyz
dp3_sat r0.w, r4.xyz, r1.xyz
pow r1.w, r0.w, c9.x
mad r3.xyz, c4.xyz, r1.www, r3.xyz
add r4.xyz, c2.xyz, -v1.xyz
nrm r5.xyz, r4.xyz
dp3 r0.w, -r5.xyz, r0.xyz
add r0.w, r0.w, r0.w
mad r4.xyz, r0.xyz, -r0.www, -r5.xyz
dp3_sat r0.w, r0.xyz, r5.xyz
mad r2.xyz, c6.xyz, r0.www, r2.xyz
dp3_sat r0.w, r4.xyz, r1.xyz
pow r1.w, r0.w, c9.x
mad r3.xyz, c6.xyz, r1.www, r3.xyz
add r4.xyz, c3.xyz, -v1.xyz
nrm r5.xyz, r4.xyz
dp3 r0.w, -r5.xyz, r0.xyz
add r0.w, r0.w, r0.w
mad r4.xyz, r0.xyz, -r0.www, -r5.xyz
dp3_sat r0.x, r0.xyz, r5.xyz
mad r0.xyz, c7.xyz, r0.xxx, r2.xyz
dp3_sat r0.w, r4.xyz, r1.xyz
pow r1.x, r0.w, c9.x
mad r1.xyz, c7.xyz, r1.xxx, r3.xyz
texld r2, v2.xy, s0
mad oC0.xyz, r2.xyz, r0.xyz, r1.xyz
mov oC0.w, r2.w
