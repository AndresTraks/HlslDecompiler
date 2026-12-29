struct GS_IN
{
	float4 position : POSITION;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	uint id : ID;
	float f : F;
};

[maxvertexcount(3)]
void main(triangle GS_IN i[3], uint sv_primitiveid : SV_PrimitiveID, inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	float t0 = (float)sv_primitiveid;
	[loop]
	for (int j = 0; j < 3; j++) {
		o.sv_position = i[j].position;
		o.id = i[j].position.x > 0 ? asuint(i[j].position.y) : j + sv_primitiveid;
		o.f = i[j].position.z > 0 ? asfloat(sv_primitiveid) : t0;
		stream.Append(o);
	}
}
