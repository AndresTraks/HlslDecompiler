cbuffer C : register(b0)
{
	float Weights[64];
};

Buffer<uint4> Prefix;
StructuredBuffer<float3> Points : register(t1);
RWStructuredBuffer<float3> Out : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	int4 r2;
	int4 r3;
	int4 r4;
	int4 r5;
	float3 r6;
	r0.x = sv_dispatchthreadid.x << 1;
	r0.xy = Prefix.Load(r0.x).xy;
	r0.z = sv_dispatchthreadid.x * 2 + 1;
	r0.z = Prefix.Load(r0.z).x;
	r0.z = r0.z + -1;
	r0.z = min((uint)r0.z, 12);
	r0.w = r0.x << 1;
	r1.x = (1 & ~(2147483647 << 1)) | ((r0.x << 1) & (2147483647 << 1));
	r1.yz = r0.xy + int2(-1, 1);
	r2.xyz = int3(0, 0, 0);
	r3.xyz = int3(0, 0, 0);
	r1.w = 2;
	r4.x = 4;
	while (true) {
		r2.w = ((uint)r4.x >= (uint)r0.z) ? -1 : 0;
		if (r2.w != 0) break;
		r4.xy = r4.xx + int2(2, 1);
		r4.yzw = asint(Points[r4.y]);
		r2.w = r1.w << 1;
		r2.w = r1.x + r2.w;
		r5.xyz = asint(Points[r4.x]);
		r3.w = r1.w + 1;
		r5.w = (uint)r3.w % (uint)r0.x;
		r5.w = r5.w << 1;
		r5.w = r0.w + r5.w;
		r6 = asfloat(r5.xyz) * Weights[r5.w].xxx;
		r6 = asfloat(r4.yzw) * Weights[r2.w].xxx + r6.xyz;
		r2.xyz = asint(asfloat(r2.xyz) + r6.xyz);
		r2.w = r1.w + r1.y;
		r2.w = (uint)r2.w % (uint)r0.x;
		r2.w = r2.w << 1;
		r2.w = r1.x + r2.w;
		r5.w = r0.x + r3.w;
		r5.w = r5.w + -1;
		r5.w = (uint)r5.w % (uint)r0.x;
		r5.w = r5.w << 1;
		r5.w = r0.w + r5.w;
		r5.xyz = asint(asfloat(r5.xyz) * Weights[r5.w].xxx);
		r4.yzw = asint(asfloat(r4.yzw) * Weights[r2.w].xxx + asfloat(r5.xyz));
		r3.xyz = asint(asfloat(r3.xyz) + asfloat(r4.yzw));
		r1.w = r3.w;
	}
	r0.x = (uint)r1.z % (uint)r0.y;
	r0.x = asint((float)(uint)r0.x);
	r0.xyz = asint(asfloat(r3.xyz) * asfloat(r0.xxx) + asfloat(r2.xyz));
	Out[sv_dispatchthreadid.x] = asfloat(r0.xyz);
}
