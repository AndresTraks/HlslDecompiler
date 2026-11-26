hs_5_0
hs_decls
dcl_input_control_point_count 3
dcl_output_control_point_count 3
dcl_tessellator_domain domain_tri
dcl_tessellator_partitioning partitioning_fractional_odd
dcl_tessellator_output_primitive output_triangle_cw
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
hs_fork_phase
dcl_hs_fork_phase_instance_count 3
dcl_input vForkInstanceID
dcl_output_siv o0.x, finalTriUeq0EdgeTessFactor
dcl_output_siv o1.x, finalTriVeq0EdgeTessFactor
dcl_output_siv o2.x, finalTriWeq0EdgeTessFactor
dcl_temps 1
dcl_indexrange o0 3
mov r0.x, vForkInstanceID.x
mov o[r0.x].x, cb0[0].x
ret
hs_fork_phase
dcl_output_siv o3.x, finalTriInsideTessFactor
mov o3.x, cb0[0].x
ret
hs_fork_phase
dcl_hs_fork_phase_instance_count 4
dcl_input vForkInstanceID
dcl_input vicp[3][0].xyz
dcl_input vicp[3][1].xyz
dcl_output o0.yzw
dcl_output o1.yzw
dcl_output o2.yzw
dcl_output o3.yzw
dcl_temps 2
dcl_indexrange o0 4
iadd r0.xy, -vForkInstanceID.xx, l(1, 4, 0, 0)
ult r0.z, vForkInstanceID.x, l(2)
movc r0.x, r0.z, r0.x, r0.y
iadd r0.y, vForkInstanceID.x, l(-1)
movc r0.y, r0.z, vForkInstanceID.x, r0.y
add r1.xyz, -vicp[r0.y][0].xyz, vicp[r0.x][0].xyz
mad r0.xzw, vicp[r0.y][0].xyz, l(2, 0, 2, 2), vicp[r0.x][0].xyz
dp3 r1.x, r1.xyz, vicp[r0.y][1].xyz
mad r0.xyz, -r1.xxx, vicp[r0.y][1].xyz, r0.xzw
mul r0.xyz, r0.xyz, l(0.333333343, 0.333333343, 0.333333343, 0)
mov r0.w, vForkInstanceID.x
mov o[r0.w].yzw, r0.xyz
ret
hs_fork_phase
dcl_hs_fork_phase_instance_count 2
dcl_input vForkInstanceID
dcl_input vicp[3][0].xyz
dcl_input vicp[3][1].xyz
dcl_output o4.xyz
dcl_output o5.xyz
dcl_temps 2
dcl_indexrange o4 2
ult r0.x, vForkInstanceID.x, l(1)
movc r0.x, r0.x, l(0), l(2)
iadd r0.y, vForkInstanceID.x, l(2)
udiv null, r0.y, r0.y, l(3)
add r1.xyz, -vicp[r0.y][0].xyz, vicp[r0.x][0].xyz
mad r0.xzw, vicp[r0.y][0].xyz, l(2, 0, 2, 2), vicp[r0.x][0].xyz
dp3 r1.x, r1.xyz, vicp[r0.y][1].xyz
mad r0.xyz, -r1.xxx, vicp[r0.y][1].xyz, r0.xzw
mul r0.xyz, r0.xyz, l(0.333333343, 0.333333343, 0.333333343, 0)
mov r0.w, vForkInstanceID.x
mov o[r0.w + 4].xyz, r0.xyz
ret
hs_fork_phase
dcl_hs_fork_phase_instance_count 3
dcl_input vForkInstanceID
dcl_input vicp[3][0].xyz
dcl_input vicp[3][1].xyz
dcl_output o6.xyz
dcl_output o7.xyz
dcl_output o8.xyz
dcl_temps 3
dcl_indexrange o6 3
iadd r0.x, vForkInstanceID.x, l(1)
udiv null, r0.x, r0.x, l(3)
mov r0.y, vForkInstanceID.x
add r1.xyz, vicp[r0.y][1].xyz, vicp[r0.x][1].xyz
add r0.xzw, -vicp[r0.y][0].xyz, vicp[r0.x][0].xyz
dp3 r1.w, r0.xzw, r1.xyz
add r1.w, r1.w, r1.w
dp3 r2.x, r0.xzw, r0.xzw
div r1.w, r1.w, r2.x
mad r0.xzw, -r1.www, r0.xzw, r1.xyz
dp3 r1.x, r0.xzw, r0.xzw
rsq r1.x, r1.x
mul r0.xzw, r0.xzw, r1.xxx
mov o[r0.y + 6].xyz, r0.xzw
ret
