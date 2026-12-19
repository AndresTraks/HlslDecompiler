ps_3_0
dcl_texcoord v0.xy
dcl_texcoord1 v1.xyz
dcl_texcoord2 v2.x
dcl_2d s0
add r0.x, -c1.x, v2.x
mul_sat r0.x, r0.x, c1.y
mul r0.x, r0.x, c1.z
mul r0.yzw, c0.xyz, v1.xyz
texld r1, v0.xy, s0
mul r2.xyz, r0.yzw, r1.xyz
mad r0.yzw, r1.xyz, -r0.yzw, c2.xyz
mov oC0.w, r1.w
mad oC0.xyz, r0.xxx, r0.yzw, r2.xyz
