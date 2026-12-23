struct P
{
	float3 pos;
	float life;
	float3 vel;
	uint flags;
};

StructuredBuffer<P> src : register(t0);
RWStructuredBuffer<P> dst : register(u0);
AppendStructuredBuffer<P> keep : register(u1);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	P t0 = src[sv_dispatchthreadid.x];
	if ((t0.flags & 1) != 0) {
		keep.Append(t0);
	}
	dst[sv_dispatchthreadid.x] = t0;
}
