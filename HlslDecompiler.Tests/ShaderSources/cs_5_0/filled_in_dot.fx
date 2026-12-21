struct I
{
	float4x3 m;
	uint k;
};

StructuredBuffer<I> inst : register(t0);
RWStructuredBuffer<float3> o : register(u0);

[numthreads(32, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = inst[sv_dispatchthreadid.x].k;
	o[sv_dispatchthreadid.x] = mul(float4((float)sv_dispatchthreadid.x, 1, 2, (float)t0), inst[sv_dispatchthreadid.x].m);
}
