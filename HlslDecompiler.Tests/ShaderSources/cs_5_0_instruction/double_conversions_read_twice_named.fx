cbuffer C : register(b0)
{
	float x;
	float y;
};

RWStructuredBuffer<double> acc : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float4 r0;
	double2 d0;
	double d1;
	r0.x = (float)(uint)sv_dispatchthreadid.x;
	r0.y = r0.x * x;
	r0.x = r0.x + y;
	d0.y = (double)r0.x;
	d0.x = (double)r0.y;
	d1 = -(d0.y) + d0.x;
	d0.x = d0.y * d0.x;
	d0.y = d1 * 0.5;
	d0.x = d0.y + d0.x;
	acc[sv_dispatchthreadid.x] = d0.x;
}
