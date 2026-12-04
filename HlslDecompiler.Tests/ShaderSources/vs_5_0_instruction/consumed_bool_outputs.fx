ConsumeStructuredBuffer<bool> flags : register(u0);
ConsumeStructuredBuffer<bool2> pairs : register(u1);

struct VS_OUT
{
	bool flag : FLAG;
	bool2 pair : PAIR;
	float4 sv_position : SV_Position;
};

VS_OUT main(float4 position : POSITION)
{
	VS_OUT o;

	int2 r0;
	bool consumed0 = flags.Consume();
	bool2 consumed1 = pairs.Consume();
	r0.y = consumed1.x;
	o.pair.x = r0.y;
	o.flag = consumed0.x;
	o.pair.y = consumed1.y;
	o.sv_position = position;

	return o;
}
