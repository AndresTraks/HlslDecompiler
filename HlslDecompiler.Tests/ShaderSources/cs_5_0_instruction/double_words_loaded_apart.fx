struct Mixed
{
	float f;
	uint u[4];
	double d;
	float3 v;
};

RWStructuredBuffer<Mixed> data : register(u0);
RWStructuredBuffer<float4> result : register(u1);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	r0.x = sv_dispatchthreadid.x;
	r0.y = 12;
	InterlockedAdd(data[r0.x].u[2], 1);
	{
		uint2 bits;
		asuint(data[sv_dispatchthreadid.x].d, bits.x, bits.y);
		r0.x = asint(bits.x);
	}
	r1.xyz = asint(data[sv_dispatchthreadid.x].v);
	{
		uint2 bits;
		asuint(data[sv_dispatchthreadid.x].d, bits.x, bits.y);
		r1.w = asint(bits.y);
	}
	r0.y = r1.w;
	r0.x = asint((float)asdouble(asuint(r0.x), asuint(r0.y)));
	r1.w = asint(data[sv_dispatchthreadid.x].f);
	r0 = asint(asfloat(r0.x) + asfloat(r1));
	result[sv_dispatchthreadid.x] = asfloat(r0);
}
