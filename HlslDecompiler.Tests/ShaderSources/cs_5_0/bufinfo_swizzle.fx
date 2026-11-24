Buffer<float4> tb;
ByteAddressBuffer rb : register(t1);
StructuredBuffer<float2> sb : register(t2);
RWStructuredBuffer<float4> o : register(u0);

[numthreads(32, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0;
	tb.GetDimensions(t0);
	uint2 t1;
	sb.GetDimensions(t1.x, t1.y);
	uint t2;
	rb.GetDimensions(t2);
	o[sv_dispatchthreadid.x] = float4((float)t0, asfloat(t2), (float)(t1.x * 8), tb.Load(sv_dispatchthreadid.x % t0).x);
}
