Texture2DMS<uint, 4> s;
RWTexture2D<uint> o : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	int4 r2;
	float4 r3;
	r0.xy = sv_dispatchthreadid.xy;
	r0.zw = int2(0, 0);
	r1.x = s.Load(r0.xy, 1).x;
	r1.y = r1.x & 1023;
	r2.x = asint((float)(uint)r1.y);
	r1.yz = ((uint2)r1.xx >> int2(10, 20)) & int2(1023, 1023);
	r1.x = (uint)r1.x >> 30;
	r2.yzw = asint((float3)(uint3)r1.yzx);
	r1 = asint(asfloat(r2) * float4(0.000977517106, 0.000977517106, 0.000977517106, 0.333333343));
	r2.x = s.Load(r0.xy, 0).x;
	r2.y = r2.x & 1023;
	r3.x = (float)(uint)r2.y;
	r2.yz = ((uint2)r2.xx >> int2(10, 20)) & int2(1023, 1023);
	r2.x = (uint)r2.x >> 30;
	r3.yzw = (float3)(uint3)r2.yzx;
	r1 = asint(r3 * float4(0.000977517106, 0.000977517106, 0.000977517106, 0.333333343) + asfloat(r1));
	r2.x = s.Load(r0.xy, 2).x;
	r0.x = s.Load(r0.xy, 3).x;
	r0.y = r2.x & 1023;
	r3.x = (float)(uint)r0.y;
	r0.yz = ((uint2)r2.xx >> int2(10, 20)) & int2(1023, 1023);
	r0.w = (uint)r2.x >> 30;
	r3.yzw = (float3)(uint3)r0.yzw;
	r1 = asint(r3 * float4(0.000977517106, 0.000977517106, 0.000977517106, 0.333333343) + asfloat(r1));
	r0.y = r0.x & 1023;
	r2.x = asint((float)(uint)r0.y);
	r0.yz = ((uint2)r0.xx >> int2(10, 20)) & int2(1023, 1023);
	r0.x = (uint)r0.x >> 30;
	r2.yzw = asint((float3)(uint3)r0.yzx);
	r0 = asint(asfloat(r2) * float4(0.000977517106, 0.000977517106, 0.000977517106, 0.333333343) + asfloat(r1));
	r0 = asint(asfloat(r0) * float4(255.75, 255.75, 255.75, 0.75) + float4(0.5, 0.5, 0.5, 0.5));
	r0 = (uint4)asfloat(r0);
	r0.x = r0.y * 1024 + r0.x;
	r0.x = r0.z * 1048576 + r0.x;
	r0.x = r0.w * 1073741824 + r0.x;
	o[sv_dispatchthreadid.xy] = r0.x;
}
