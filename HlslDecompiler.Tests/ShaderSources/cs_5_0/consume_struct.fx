struct P
{
	float4 c;
	int n;
};

ConsumeStructuredBuffer<P> inq : register(u0);
RWStructuredBuffer<float4> o : register(u1);

[numthreads(32, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	P t0 = inq.Consume();
	o[sv_dispatchthreadid.x] = (float)asint(t0.n) * t0.c;
}
