ds_5_0
dcl_input_control_point_count 16
dcl_tessellator_domain domain_quad
dcl_globalFlags refactoringAllowed
dcl_immediateConstantBuffer { { 1, 0, 0, 0 }, { 0, 1, 0, 0 }, { 0, 0, 1, 0 }, { 0, 0, 0, 1 } }
dcl_constantbuffer CB0[4], immediateIndexed
dcl_input vDomain.xy
dcl_input vicp[16][0].xyz
dcl_output_siv o0, position
dcl_temps 6
add r0.xy, -vDomain.xy, l(1, 1, 0, 0)
mul r0.zw, r0.xy, r0.xy
mul r1.xy, vDomain.xy, l(3, 3, 0, 0)
mul r1.zw, r1.xy, vDomain.xy
mul r2.xy, vDomain.xy, vDomain.xy
mul r2.zw, r0.xy, r0.zw
mul r0.zw, r0.zw, r1.xy
mul r0.xy, r0.xy, r1.zw
mul r1.xy, r2.xy, vDomain.xy
mov r3.x, r2.w
mov r3.yz, r0.wy
mov r3.w, r1.y
mov r4.xyz, l(0, 0, 0, 0)
mov r0.y, l(0)
loop
ige r0.w, r0.y, l(4)
breakc_nz r0.w
ishl r0.w, r0.y, l(2)
mul r1.yzw, r2.zzz, vicp[r0.w][0].xyz
dp4 r0.w, r3, icb[r0.y]
mad r1.yzw, r1.yzw, r0.www, r4.xyz
imad r2.xyw, r0.yyy, l(4, 4, 0, 4), l(1, 2, 0, 3)
mul r5.xyz, r0.zzz, vicp[r2.x][0].xyz
mad r1.yzw, r5.xyz, r0.www, r1.yzw
mul r5.xyz, r0.xxx, vicp[r2.y][0].xyz
mad r1.yzw, r5.xyz, r0.www, r1.yzw
mul r2.xyw, r1.xxx, vicp[r2.w][0].xyz
mad r4.xyz, r2.xyw, r0.www, r1.yzw
iadd r0.y, r0.y, l(1)
endloop
mov r4.w, l(1)
dp4 o0.x, r4, cb0[0]
dp4 o0.y, r4, cb0[1]
dp4 o0.z, r4, cb0[2]
dp4 o0.w, r4, cb0[3]
ret
