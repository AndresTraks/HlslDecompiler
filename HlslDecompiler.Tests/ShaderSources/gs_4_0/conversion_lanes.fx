struct GS_IN
{
	float4 sv_position : SV_Position;
	uint f : F;
	float w : W;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	uint f : F;
	float w : W;
};

[maxvertexcount(4)]
void main(point GS_IN i[1], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	[loop]
	for (uint j = 0; j < 4; j++) {
		o.sv_position = float4(0.100000001 * (float2)uint2(j & 1, j >> 1) + i[0].sv_position.xy, i[0].sv_position.zw);
		o.f = i[0].f | (j << 8);
		o.w = asfloat(i[0].f) * (float)j;
		stream.Append(o);
	}
}
