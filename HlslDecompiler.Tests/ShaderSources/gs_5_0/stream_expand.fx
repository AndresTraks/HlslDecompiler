struct GS_IN
{
	float4 sv_position : SV_Position;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
};

[maxvertexcount(3)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	[loop]
	for (int j = 0; j < 3; j++) {
		o.sv_position = float4(0.100000001 + i[j].sv_position.x, i[j].sv_position.yzw);
		stream.Append(o);
	}
	stream.RestartStrip();
}
