cbuffer Transforms : register(b0)
{
	row_major float3x4 rows;
	float4x3 columns;
};

RWStructuredBuffer<float4> output : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	float4 r1;
	r0.x = (uint)sv_dispatchthreadid.x % 3;
	r1 = rows[r0.x] + transpose(columns)[r0.x];
	r0 = asint(r1 + transpose(columns)[r0.x].y);
	output[sv_dispatchthreadid.x] = asfloat(r0);
}
