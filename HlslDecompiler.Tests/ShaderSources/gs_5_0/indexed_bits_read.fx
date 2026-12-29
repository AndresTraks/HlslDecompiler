struct GS_IN
{
	float4 position : POSITION;
	uint id : ID;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float f : F;
};

[maxvertexcount(3)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	[loop]
	for (int j = 0; j < 3; j++) {
		o.sv_position = i[j].position;
		o.f = i[j].position.x > 0 ? asfloat(i[j].id) : i[j].position.y;
		stream.Append(o);
	}
}
