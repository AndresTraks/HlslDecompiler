cbuffer Weights : register(b0)
{
	uint count;
	float4 weights[4];
};

void main(float4 position : POSITION, out float4 sv_position : SV_Position, out float2 weight[4] : WEIGHT)
{
	int2 r0;
	r0.x = 0;
	while (true) {
		r0.y = ((uint)r0.x >= count) ? -1 : 0;
		if (r0.y != 0) break;
		weight[r0.x] = weights[r0.x].xy;
		r0.x = r0.x + 1;
	}
	sv_position = position;
}
