Texture2DMS<uint, 4> s;
RWTexture2D<uint> o : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = s.Load(sv_dispatchthreadid.xy, 0).x;
	uint t1 = s.Load(sv_dispatchthreadid.xy, 1).x;
	uint t2 = s.Load(sv_dispatchthreadid.xy, 2).x;
	uint t3 = s.Load(sv_dispatchthreadid.xy, 3).x;
	uint4 t4 = (uint4)(float4(255.75, 255.75, 255.75, 0.75) * (float4(0.000977517106, 0.000977517106, 0.000977517106, 0.333333343) * (float4)uint4(t0 & 1023, (t0 >> int2(10, 20)) & 1023, t0 >> 30) + float4(0.000977517106, 0.000977517106, 0.000977517106, 0.333333343) * (float4)uint4(t1 & 1023, (t1 >> int2(10, 20)) & 1023, t1 >> 30) + float4(0.000977517106, 0.000977517106, 0.000977517106, 0.333333343) * (float4)uint4(t2 & 1023, (t2 >> int2(10, 20)) & 1023, t2 >> 30) + float4(0.000977517106, 0.000977517106, 0.000977517106, 0.333333343) * (float4)uint4(t3 & 1023, (t3 >> int2(10, 20)) & 1023, t3 >> 30)) + 0.5);
	uint t5 = 1024 * t4.y + t4.x + 1048576 * t4.z;
	o[sv_dispatchthreadid.xy] = 1073741824 * t4.w + t5;
}
