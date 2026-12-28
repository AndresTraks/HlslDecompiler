cbuffer cb : register(b0)
{
	float dt;
	uint spawn;
};

struct GS_IN
{
	float4 position : POSITION;
	float texcoord : TEXCOORD;
};

struct GS_OUT
{
	float4 position : POSITION;
	float texcoord : TEXCOORD;
};

[maxvertexcount(8)]
void main(point GS_IN i[1], inout PointStream<GS_OUT> stream)
{
	GS_OUT o;

	int4 r0;
	int3 r1;
	float4 r2;
	r0.x = asint(-(dt) + i[0].texcoord);
	r0.y = (0 < asfloat(r0.x)) ? -1 : 0;
	if (r0.y != 0) {
		o.position = i[0].position;
		o.texcoord = asfloat(r0.x);
		stream.Append(o);
	}
	r0.x = (10 < i[0].texcoord) ? -1 : 0;
	if (r0.x != 0) {
		r0.yzw = int3(0, 0, 0);
		r1.x = 0;
		while (true) {
			r1.y = ((uint)r1.x < spawn) ? -1 : 0;
			r1.z = ((uint)r1.x < 7) ? -1 : 0;
			r1.y = r1.z & r1.y;
			if (r1.y == 0) break;
			r0.x = asint((float)(uint)r1.x);
			r2 = asfloat(r0) + i[0].position;
			o.position = r2;
			o.texcoord = 5;
			stream.Append(o);
			r1.x = r1.x + 1;
		}
	}
}
