#include "pch-cpp.hpp"





template <typename T1>
struct VirtualActionInvoker1
{
	typedef void (*Action)(void*, T1, const RuntimeMethod*);

	static inline void Invoke (Il2CppMethodSlot slot, RuntimeObject* obj, T1 p1)
	{
		const VirtualInvokeData& invokeData = il2cpp_codegen_get_virtual_invoke_data(slot, obj);
		((Action)invokeData.methodPtr)(obj, p1, invokeData.method);
	}
};
template <typename R>
struct VirtualFuncInvoker0
{
	typedef R (*Func)(void*, const RuntimeMethod*);

	static inline R Invoke (Il2CppMethodSlot slot, RuntimeObject* obj)
	{
		const VirtualInvokeData& invokeData = il2cpp_codegen_get_virtual_invoke_data(slot, obj);
		return ((Func)invokeData.methodPtr)(obj, invokeData.method);
	}
};
template <typename R, typename T1>
struct VirtualFuncInvoker1
{
	typedef R (*Func)(void*, T1, const RuntimeMethod*);

	static inline R Invoke (Il2CppMethodSlot slot, RuntimeObject* obj, T1 p1)
	{
		const VirtualInvokeData& invokeData = il2cpp_codegen_get_virtual_invoke_data(slot, obj);
		return ((Func)invokeData.methodPtr)(obj, p1, invokeData.method);
	}
};
template <typename R, typename T1, typename T2, typename T3, typename T4, typename T5>
struct VirtualFuncInvoker5
{
	typedef R (*Func)(void*, T1, T2, T3, T4, T5, const RuntimeMethod*);

	static inline R Invoke (Il2CppMethodSlot slot, RuntimeObject* obj, T1 p1, T2 p2, T3 p3, T4 p4, T5 p5)
	{
		const VirtualInvokeData& invokeData = il2cpp_codegen_get_virtual_invoke_data(slot, obj);
		return ((Func)invokeData.methodPtr)(obj, p1, p2, p3, p4, p5, invokeData.method);
	}
};
struct InterfaceActionInvoker0
{
	typedef void (*Action)(void*, const RuntimeMethod*);

	static inline void Invoke (Il2CppMethodSlot slot, RuntimeClass* declaringInterface, RuntimeObject* obj)
	{
		const VirtualInvokeData& invokeData = il2cpp_codegen_get_interface_invoke_data(slot, obj, declaringInterface);
		((Action)invokeData.methodPtr)(obj, invokeData.method);
	}
};
template <typename R>
struct InterfaceFuncInvoker0
{
	typedef R (*Func)(void*, const RuntimeMethod*);

	static inline R Invoke (Il2CppMethodSlot slot, RuntimeClass* declaringInterface, RuntimeObject* obj)
	{
		const VirtualInvokeData& invokeData = il2cpp_codegen_get_interface_invoke_data(slot, obj, declaringInterface);
		return ((Func)invokeData.methodPtr)(obj, invokeData.method);
	}
};

struct Dictionary_2_t87EDE08B2E48F793A22DE50D6B3CC2E7EBB2DB54;
struct Dictionary_2_t514396B90715EDD83BB0470C76C2F426F9381C71;
struct Dictionary_2_t1B0AF1C2A256C9A57E3CADA363BB0053A0CDEDC3;
struct Dictionary_2_t8B428D684ADA214F1A90B42123A1536ED34C1FF8;
struct IEnumerable_1_tEE97FB3EBFE8765D0E2FC164B95E82BA5D0EAE86;
struct IEqualityComparer_1_tE9E51E7759D30CC574081E95D2B57CA0F5BA6ABF;
struct KeyCollection_tA5DBF3DE0A834603D936EA72A9B1CD1636D6405A;
struct List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B;
struct Queue_1_t3E42C0E20A2424A3D5D25D8E7EC0B2095C9D921E;
struct Task_1_t4C228DE57804012969575431CFF12D57C875552D;
struct ValueCollection_tF17E4EFE6C7A6EE34281A4B8C64AD060749929D2;
struct EntryU5BU5D_tFB8F41CDE606D2B3DC6888D2589A1587D56BC174;
struct ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031;
struct CharU5BU5D_t799905CF001DD5F13F7DBB310181FC4D8B7D0AAB;
struct DelegateU5BU5D_tC5AB7E8F745616680F337909D3A8E6C722CDF771;
struct IPAddressU5BU5D_t3AEDF3B94746C9023A4549F878AA47F702C9CD0D;
struct Int32U5BU5D_t19C97395396A72ECAF310612F0760F165060314C;
struct IntPtrU5BU5D_tFD177F8C806A6921AD7150264CCC62FA00CAD832;
struct ObjectU5BU5D_t8061030B0A12A55D5AD8652A20C922FE99450918;
struct StackTraceU5BU5D_t32FBCB20930EAF5BAE3F450FF75228E5450DA0DF;
struct StringU5BU5D_t7674CD946EC0CE7B3AE0BE70E6EE85F2ECD9F248;
struct TypeU5BU5D_t97234E1129B564EB38B8D85CAC2AD8B5B9522FFB;
struct UInt16U5BU5D_tEB7C42D811D999D2AA815BADC3FCCDD9C67B3F83;
struct Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07;
struct AsyncCallback_t7FEF460CBDCFB9C5FA2EF776984778B9A4145F4C;
struct BinaryFormatter_t5A79B3E3328D1B8FDE8C57D1E17668AD47A4466F;
struct BinaryReader_t9A6D85F0FE9AE4EBB5E8D66997DFD1D84939E158;
struct BinarySerializer_t2B6C869613EE1893C94FBE8F8D59BB053E7C7EB8;
struct Binder_t91BFCE95A7057FADF4D8A1A342AFE52872246235;
struct CallBack_tB1451B9BE0D25A609A8EC77AC1EC97770F0A9854;
struct CancellationTokenSource_tAAE1E0033BCFC233801F8CB4CED5C852B350CB7B;
struct CodePageDataItem_t52460FA30AE37F4F26ACB81055E58002262F19F2;
struct Decoder_tE16E789E38B25DD304004FC630EA8B21000ECBBC;
struct DecoderFallback_t7324102215E4ED41EC065C02EB501CB0BC23CD90;
struct Delegate_t;
struct DelegateData_t9B286B493293CD2D23A5B2B5EF0E5B1324C2B77E;
struct EncoderFallback_tD2C40CE114AA9D8E1F7196608B2D088548015293;
struct Encoding_t65CDEF28CF20A7B8C92E85A4E808920C2465F095;
struct Enum_t2A1A94B24E3B776EEF4E5E485E290BB9D4D072E2;
struct Exception_t;
struct GameObject_t76FEDD663AB33C991A9C9A23129337651094216F;
struct IAsyncResult_t7B9B5A0ECB35DCEC31B8A8122C37D687369253B5;
struct IDictionary_t6D03155AF1FA9083817AA5B6AD7DEEACC26AB220;
struct IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484;
struct IPHostEntry_tAAAEB0F40DB9F28BE601B5FE7DA1D76191C94490;
struct ISerializer_t400AFEF7F48B47CF00842A212BEE3AB1642C3585;
struct ISurrogateSelector_t35CC72FCAD57FCB71968799C400627F09E81FB01;
struct JsonSerializer_t3D397B466D6F79993C7C5218F0DFDC1CD4258A0A;
struct MemberFilter_tF644F1AE82F611B677CE1964D5A3277DDA21D553;
struct MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2;
struct MessagePacker_t8B376022B6293642547D21747B5A836A279FCE7C;
struct MethodInfo_t;
struct MonoBehaviour_t532A11E69716D348D8AA7F854AFCBFCB8AD17F71;
struct NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850;
struct NetworkStream_tF39C3684B6D572BF47F518AD1DB1F4B12CEE4AE0;
struct NotSupportedException_t1429765983D409BD2986508963C98D214E4EBF4A;
struct Object_tC12DECB6760A7F2CBF65D9DCF18D044C2D97152C;
struct SafeSerializationManager_tCBB85B95DFD1634237140CD892E82D06ECB3F5E6;
struct SemaphoreSlim_t0D5CB5685D9BFA5BF95CEC6E7395490F933E8DB2;
struct SerializationBinder_tB959BF0F4EF3F8611E5891A7011DD99F9FD69E2A;
struct Socket_t1F49472CDA22B581C29A258225ABF3ADA9DED67E;
struct Stream_tF844051B786E8F7F4244DBD218D74E8617B9A2DE;
struct String_t;
struct TcpClient_t753B702EE06B59897564F75CEBFB6C8AFF10BD58;
struct Type_t;
struct Void_t4861ACF8F4594C3437BB48B6E56783494B843915;
struct U3CReceiveCoroutineU3Ed__16_tA06BE656AE86F81DC5B7F0B971B2B0BB31692182;
struct U3CWriteCoroutineU3Ed__17_t82193E466226D5C5CD2374101D3558F5366E2DD9;
struct ReadWriteTask_t0821BF49EE38596C7734E86E1A6A39D769BE2C05;

IL2CPP_EXTERN_C RuntimeClass* Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* BinaryFormatter_t5A79B3E3328D1B8FDE8C57D1E17668AD47A4466F_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* BinaryReader_t9A6D85F0FE9AE4EBB5E8D66997DFD1D84939E158_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* Debug_t8394C7EEAECA3689C2C9B9DE9C7166D73596276F_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* Exception_t_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* GameObject_t76FEDD663AB33C991A9C9A23129337651094216F_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* IAsyncResult_t7B9B5A0ECB35DCEC31B8A8122C37D687369253B5_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* IDisposable_t030E0496B4E0E4E4F086825007979AF51F7248C5_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* JsonMapper_t48F715F5648F382339977CF85BAC5BB93E4D3CF4_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* JsonSerializer_t3D397B466D6F79993C7C5218F0DFDC1CD4258A0A_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* MessageType_t5089ABF1B3925FC6BC579365E41206F38B0564F1_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* NotSupportedException_t1429765983D409BD2986508963C98D214E4EBF4A_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* Object_tC12DECB6760A7F2CBF65D9DCF18D044C2D97152C_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C RuntimeClass* SerializerFactory_t1966D5EC11BE54DCDABDBB90926D01CFF7720027_il2cpp_TypeInfo_var;
IL2CPP_EXTERN_C String_t* _stringLiteral4E571F4687F61C4883583F1184A99F6B82B31A34;
IL2CPP_EXTERN_C String_t* _stringLiteral53A1E77DB6EE0A786991D6A5884FC4FA07BB7299;
IL2CPP_EXTERN_C String_t* _stringLiteral5515CFD3472FDCAD246FE584B96ECCC34E6D7577;
IL2CPP_EXTERN_C String_t* _stringLiteral7366CFF560A2BF939839C21777357164A9E0A9E0;
IL2CPP_EXTERN_C String_t* _stringLiteral819C916557EB67B36AEF8085CE85528CB82FA253;
IL2CPP_EXTERN_C String_t* _stringLiteralE1C15CAFA418A0B532C8104CEB3DA2EE627252D8;
IL2CPP_EXTERN_C const RuntimeMethod* Dictionary_2_ContainsKey_m0F2609B8498FDA7E123AAC62CDAB40CDD61594FB_RuntimeMethod_var;
IL2CPP_EXTERN_C const RuntimeMethod* Dictionary_2_get_Item_m8512A4C3702554252B93A90607FD582425F33C85_RuntimeMethod_var;
IL2CPP_EXTERN_C const RuntimeMethod* GameObject_AddComponent_TisNetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850_m9B4A5819BD52E140749F20D7D4FDDC69D71C5793_RuntimeMethod_var;
IL2CPP_EXTERN_C const RuntimeMethod* List_1_AddRange_mF51C7242A9710C837B9158D0D120549E49E4FB67_RuntimeMethod_var;
IL2CPP_EXTERN_C const RuntimeMethod* List_1_ToArray_m23F8BB7CABADC11EBCAB5AB701B75F56C865BE24_RuntimeMethod_var;
IL2CPP_EXTERN_C const RuntimeMethod* List_1__ctor_mC411581553467A7DB76C06E5E5FCA34E4EC621B9_RuntimeMethod_var;
IL2CPP_EXTERN_C const RuntimeMethod* U3CReceiveCoroutineU3Ed__16_System_Collections_IEnumerator_Reset_m917CAD9EFDF320D1B3546937788E59DEBBBF03AD_RuntimeMethod_var;
IL2CPP_EXTERN_C const RuntimeMethod* U3CWriteCoroutineU3Ed__17_System_Collections_IEnumerator_Reset_mA2A583B2C58CA51FA6B0ECA068AD0F24096314BD_RuntimeMethod_var;
struct Delegate_t_marshaled_com;
struct Delegate_t_marshaled_pinvoke;
struct Exception_t_marshaled_com;
struct Exception_t_marshaled_pinvoke;

struct ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031;
struct IPAddressU5BU5D_t3AEDF3B94746C9023A4549F878AA47F702C9CD0D;

IL2CPP_EXTERN_C_BEGIN
IL2CPP_EXTERN_C_END

#ifdef __clang__
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Winvalid-offsetof"
#pragma clang diagnostic ignored "-Wunused-variable"
#endif
struct Dictionary_2_t1B0AF1C2A256C9A57E3CADA363BB0053A0CDEDC3  : public RuntimeObject
{
	Int32U5BU5D_t19C97395396A72ECAF310612F0760F165060314C* ____buckets;
	EntryU5BU5D_tFB8F41CDE606D2B3DC6888D2589A1587D56BC174* ____entries;
	int32_t ____count;
	int32_t ____freeList;
	int32_t ____freeCount;
	int32_t ____version;
	RuntimeObject* ____comparer;
	KeyCollection_tA5DBF3DE0A834603D936EA72A9B1CD1636D6405A* ____keys;
	ValueCollection_tF17E4EFE6C7A6EE34281A4B8C64AD060749929D2* ____values;
	RuntimeObject* ____syncRoot;
};
struct List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B  : public RuntimeObject
{
	ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* ____items;
	int32_t ____size;
	int32_t ____version;
	RuntimeObject* ____syncRoot;
};
struct U3CPrivateImplementationDetailsU3E_t0F5473E849A5A5185A9F4C5246F0C32816C49FCA  : public RuntimeObject
{
};
struct BinaryReader_t9A6D85F0FE9AE4EBB5E8D66997DFD1D84939E158  : public RuntimeObject
{
	Stream_tF844051B786E8F7F4244DBD218D74E8617B9A2DE* ___m_stream;
	ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* ___m_buffer;
	Decoder_tE16E789E38B25DD304004FC630EA8B21000ECBBC* ___m_decoder;
	ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* ___m_charBytes;
	CharU5BU5D_t799905CF001DD5F13F7DBB310181FC4D8B7D0AAB* ___m_singleChar;
	CharU5BU5D_t799905CF001DD5F13F7DBB310181FC4D8B7D0AAB* ___m_charBuffer;
	int32_t ___m_maxCharsSize;
	bool ___m_2BytesPerChar;
	bool ___m_isMemoryStream;
	bool ___m_leaveOpen;
};
struct BinarySerializer_t2B6C869613EE1893C94FBE8F8D59BB053E7C7EB8  : public RuntimeObject
{
};
struct Encoding_t65CDEF28CF20A7B8C92E85A4E808920C2465F095  : public RuntimeObject
{
	int32_t ___m_codePage;
	CodePageDataItem_t52460FA30AE37F4F26ACB81055E58002262F19F2* ___dataItem;
	bool ___m_deserializedFromEverett;
	bool ___m_isReadOnly;
	EncoderFallback_tD2C40CE114AA9D8E1F7196608B2D088548015293* ___encoderFallback;
	DecoderFallback_t7324102215E4ED41EC065C02EB501CB0BC23CD90* ___decoderFallback;
};
struct IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484  : public RuntimeObject
{
	uint32_t ____addressOrScopeId;
	UInt16U5BU5D_tEB7C42D811D999D2AA815BADC3FCCDD9C67B3F83* ____numbers;
	String_t* ____toString;
	int32_t ____hashCode;
};
struct IPHostEntry_tAAAEB0F40DB9F28BE601B5FE7DA1D76191C94490  : public RuntimeObject
{
	String_t* ___hostName;
	StringU5BU5D_t7674CD946EC0CE7B3AE0BE70E6EE85F2ECD9F248* ___aliases;
	IPAddressU5BU5D_t3AEDF3B94746C9023A4549F878AA47F702C9CD0D* ___addressList;
	bool ___isTrustedHost;
};
struct JsonSerializer_t3D397B466D6F79993C7C5218F0DFDC1CD4258A0A  : public RuntimeObject
{
};
struct MarshalByRefObject_t8C2F4C5854177FD60439EB1FCCFC1B3CFAFE8DCE  : public RuntimeObject
{
	RuntimeObject* ____identity;
};
struct MarshalByRefObject_t8C2F4C5854177FD60439EB1FCCFC1B3CFAFE8DCE_marshaled_pinvoke
{
	Il2CppIUnknown* ____identity;
};
struct MarshalByRefObject_t8C2F4C5854177FD60439EB1FCCFC1B3CFAFE8DCE_marshaled_com
{
	Il2CppIUnknown* ____identity;
};
struct MemberInfo_t  : public RuntimeObject
{
};
struct MessagePacker_t8B376022B6293642547D21747B5A836A279FCE7C  : public RuntimeObject
{
	List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B* ___bytes;
};
struct NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0  : public RuntimeObject
{
};
struct NetworkUtils_t0C16EE0DBAF5871FF8ADDFBB0392F614C480A5D2  : public RuntimeObject
{
};
struct SerializerFactory_t1966D5EC11BE54DCDABDBB90926D01CFF7720027  : public RuntimeObject
{
};
struct String_t  : public RuntimeObject
{
	int32_t ____stringLength;
	Il2CppChar ____firstChar;
};
struct ValueType_t6D9B272BD21782F0A9A14F2E41F85A50E97A986F  : public RuntimeObject
{
};
struct ValueType_t6D9B272BD21782F0A9A14F2E41F85A50E97A986F_marshaled_pinvoke
{
};
struct ValueType_t6D9B272BD21782F0A9A14F2E41F85A50E97A986F_marshaled_com
{
};
struct U3CWriteCoroutineU3Ed__17_t82193E466226D5C5CD2374101D3558F5366E2DD9  : public RuntimeObject
{
	int32_t ___U3CU3E1__state;
	RuntimeObject* ___U3CU3E2__current;
	ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* ___data;
	RuntimeObject* ___U3CasyncU3E5__2;
};
struct Boolean_t09A6377A54BE2F9E6985A8149F19234FD7DDFE22 
{
	bool ___m_value;
};
struct Byte_t94D9231AC217BE4D2E004C4CD32DF6D099EA41A3 
{
	uint8_t ___m_value;
};
struct Enum_t2A1A94B24E3B776EEF4E5E485E290BB9D4D072E2  : public ValueType_t6D9B272BD21782F0A9A14F2E41F85A50E97A986F
{
};
struct Enum_t2A1A94B24E3B776EEF4E5E485E290BB9D4D072E2_marshaled_pinvoke
{
};
struct Enum_t2A1A94B24E3B776EEF4E5E485E290BB9D4D072E2_marshaled_com
{
};
struct Int32_t680FF22E76F6EFAD4375103CBBFFA0421349384C 
{
	int32_t ___m_value;
};
struct IntPtr_t 
{
	void* ___m_value;
};
struct Stream_tF844051B786E8F7F4244DBD218D74E8617B9A2DE  : public MarshalByRefObject_t8C2F4C5854177FD60439EB1FCCFC1B3CFAFE8DCE
{
	ReadWriteTask_t0821BF49EE38596C7734E86E1A6A39D769BE2C05* ____activeReadWriteTask;
	SemaphoreSlim_t0D5CB5685D9BFA5BF95CEC6E7395490F933E8DB2* ____asyncActiveSemaphore;
};
struct UInt16_tF4C148C876015C212FD72652D0B6ED8CC247A455 
{
	uint16_t ___m_value;
};
struct UInt32_t1833D51FFA667B18A5AA4B8D34DE284F8495D29B 
{
	uint32_t ___m_value;
};
struct UInt64_t8F12534CC8FC4B5860F2A2CD1EE79D322E7A41AF 
{
	uint64_t ___m_value;
};
struct Void_t4861ACF8F4594C3437BB48B6E56783494B843915 
{
	union
	{
		struct
		{
		};
		uint8_t Void_t4861ACF8F4594C3437BB48B6E56783494B843915__padding[1];
	};
};
#pragma pack(push, tp, 1)
struct __StaticArrayInitTypeSizeU3D112_t338F22B6F3CC67FDBAE2DB73218458D355AA2089 
{
	union
	{
		struct
		{
			union
			{
			};
		};
		uint8_t __StaticArrayInitTypeSizeU3D112_t338F22B6F3CC67FDBAE2DB73218458D355AA2089__padding[112];
	};
};
#pragma pack(pop, tp)
#pragma pack(push, tp, 1)
struct __StaticArrayInitTypeSizeU3D12_t1BDD2193C3F925556BCD5FF35C0AC52DDB0CAB8F 
{
	union
	{
		struct
		{
			union
			{
			};
		};
		uint8_t __StaticArrayInitTypeSizeU3D12_t1BDD2193C3F925556BCD5FF35C0AC52DDB0CAB8F__padding[12];
	};
};
#pragma pack(pop, tp)
#pragma pack(push, tp, 1)
struct __StaticArrayInitTypeSizeU3D3315_t649EB78E077BC9042BB09E456666135FDA09E369 
{
	union
	{
		struct
		{
			union
			{
			};
		};
		uint8_t __StaticArrayInitTypeSizeU3D3315_t649EB78E077BC9042BB09E456666135FDA09E369__padding[3315];
	};
};
#pragma pack(pop, tp)
#pragma pack(push, tp, 1)
struct __StaticArrayInitTypeSizeU3D5704_tEC43C498F430B355D53463BEBC2C912910AD27CB 
{
	union
	{
		struct
		{
			union
			{
			};
		};
		uint8_t __StaticArrayInitTypeSizeU3D5704_tEC43C498F430B355D53463BEBC2C912910AD27CB__padding[5704];
	};
};
#pragma pack(pop, tp)
struct AddressFamily_t01AA8C9FD15E4727B241F1F453D88444337C7524 
{
	int32_t ___value__;
};
struct Delegate_t  : public RuntimeObject
{
	intptr_t ___method_ptr;
	intptr_t ___invoke_impl;
	RuntimeObject* ___m_target;
	intptr_t ___method;
	intptr_t ___delegate_trampoline;
	intptr_t ___extra_arg;
	intptr_t ___method_code;
	intptr_t ___interp_method;
	intptr_t ___interp_invoke_impl;
	MethodInfo_t* ___method_info;
	MethodInfo_t* ___original_method_info;
	DelegateData_t9B286B493293CD2D23A5B2B5EF0E5B1324C2B77E* ___data;
	bool ___method_is_virtual;
};
struct Delegate_t_marshaled_pinvoke
{
	intptr_t ___method_ptr;
	intptr_t ___invoke_impl;
	Il2CppIUnknown* ___m_target;
	intptr_t ___method;
	intptr_t ___delegate_trampoline;
	intptr_t ___extra_arg;
	intptr_t ___method_code;
	intptr_t ___interp_method;
	intptr_t ___interp_invoke_impl;
	MethodInfo_t* ___method_info;
	MethodInfo_t* ___original_method_info;
	DelegateData_t9B286B493293CD2D23A5B2B5EF0E5B1324C2B77E* ___data;
	int32_t ___method_is_virtual;
};
struct Delegate_t_marshaled_com
{
	intptr_t ___method_ptr;
	intptr_t ___invoke_impl;
	Il2CppIUnknown* ___m_target;
	intptr_t ___method;
	intptr_t ___delegate_trampoline;
	intptr_t ___extra_arg;
	intptr_t ___method_code;
	intptr_t ___interp_method;
	intptr_t ___interp_invoke_impl;
	MethodInfo_t* ___method_info;
	MethodInfo_t* ___original_method_info;
	DelegateData_t9B286B493293CD2D23A5B2B5EF0E5B1324C2B77E* ___data;
	int32_t ___method_is_virtual;
};
struct Exception_t  : public RuntimeObject
{
	String_t* ____className;
	String_t* ____message;
	RuntimeObject* ____data;
	Exception_t* ____innerException;
	String_t* ____helpURL;
	RuntimeObject* ____stackTrace;
	String_t* ____stackTraceString;
	String_t* ____remoteStackTraceString;
	int32_t ____remoteStackIndex;
	RuntimeObject* ____dynamicMethods;
	int32_t ____HResult;
	String_t* ____source;
	SafeSerializationManager_tCBB85B95DFD1634237140CD892E82D06ECB3F5E6* ____safeSerializationManager;
	StackTraceU5BU5D_t32FBCB20930EAF5BAE3F450FF75228E5450DA0DF* ___captured_traces;
	IntPtrU5BU5D_tFD177F8C806A6921AD7150264CCC62FA00CAD832* ___native_trace_ips;
	int32_t ___caught_in_unmanaged;
};
struct Exception_t_marshaled_pinvoke
{
	char* ____className;
	char* ____message;
	RuntimeObject* ____data;
	Exception_t_marshaled_pinvoke* ____innerException;
	char* ____helpURL;
	Il2CppIUnknown* ____stackTrace;
	char* ____stackTraceString;
	char* ____remoteStackTraceString;
	int32_t ____remoteStackIndex;
	Il2CppIUnknown* ____dynamicMethods;
	int32_t ____HResult;
	char* ____source;
	SafeSerializationManager_tCBB85B95DFD1634237140CD892E82D06ECB3F5E6* ____safeSerializationManager;
	StackTraceU5BU5D_t32FBCB20930EAF5BAE3F450FF75228E5450DA0DF* ___captured_traces;
	Il2CppSafeArray* ___native_trace_ips;
	int32_t ___caught_in_unmanaged;
};
struct Exception_t_marshaled_com
{
	Il2CppChar* ____className;
	Il2CppChar* ____message;
	RuntimeObject* ____data;
	Exception_t_marshaled_com* ____innerException;
	Il2CppChar* ____helpURL;
	Il2CppIUnknown* ____stackTrace;
	Il2CppChar* ____stackTraceString;
	Il2CppChar* ____remoteStackTraceString;
	int32_t ____remoteStackIndex;
	Il2CppIUnknown* ____dynamicMethods;
	int32_t ____HResult;
	Il2CppChar* ____source;
	SafeSerializationManager_tCBB85B95DFD1634237140CD892E82D06ECB3F5E6* ____safeSerializationManager;
	StackTraceU5BU5D_t32FBCB20930EAF5BAE3F450FF75228E5450DA0DF* ___captured_traces;
	Il2CppSafeArray* ___native_trace_ips;
	int32_t ___caught_in_unmanaged;
};
struct FormatterAssemblyStyle_t4CCE312D5A245F25EB81559ED52F386ECA54F110 
{
	int32_t ___value__;
};
struct FormatterTypeStyle_t03F7DA23A003A292EAFC6C7239A5FB10E67C9D05 
{
	int32_t ___value__;
};
struct Int32Enum_tCBAC8BA2BFF3A845FA599F303093BBBA374B6F0C 
{
	int32_t ___value__;
};
struct MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2  : public Stream_tF844051B786E8F7F4244DBD218D74E8617B9A2DE
{
	ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* ____buffer;
	int32_t ____origin;
	int32_t ____position;
	int32_t ____length;
	int32_t ____capacity;
	bool ____expandable;
	bool ____writable;
	bool ____exposable;
	bool ____isOpen;
	Task_1_t4C228DE57804012969575431CFF12D57C875552D* ____lastReadTask;
};
struct MessageType_t5089ABF1B3925FC6BC579365E41206F38B0564F1 
{
	int32_t ___value__;
};
struct NetworkStream_tF39C3684B6D572BF47F518AD1DB1F4B12CEE4AE0  : public Stream_tF844051B786E8F7F4244DBD218D74E8617B9A2DE
{
	Socket_t1F49472CDA22B581C29A258225ABF3ADA9DED67E* ____streamSocket;
	bool ____ownsSocket;
	bool ____readable;
	bool ____writeable;
	int32_t ____closeTimeout;
	bool ____cleanedUp;
	int32_t ____currentReadTimeout;
	int32_t ____currentWriteTimeout;
};
struct Object_tC12DECB6760A7F2CBF65D9DCF18D044C2D97152C  : public RuntimeObject
{
	intptr_t ___m_CachedPtr;
};
struct Object_tC12DECB6760A7F2CBF65D9DCF18D044C2D97152C_marshaled_pinvoke
{
	intptr_t ___m_CachedPtr;
};
struct Object_tC12DECB6760A7F2CBF65D9DCF18D044C2D97152C_marshaled_com
{
	intptr_t ___m_CachedPtr;
};
struct RuntimeTypeHandle_t332A452B8B6179E4469B69525D0FE82A88030F7B 
{
	intptr_t ___value;
};
struct StreamingContextStates_t5EE358E619B251608A9327618C7BFE8638FC33C1 
{
	int32_t ___value__;
};
struct TypeFilterLevel_t4CFC812CEE96910D8935844A5F8FB7A437BFB711 
{
	int32_t ___value__;
};
struct ClientState_t044A6FE258AA3B9FDDDF85D71F429666A72E9045 
{
	int32_t ___value__;
};
struct Component_t39FBE53E5EFCF4409111FB22C15FF73717632EC3  : public Object_tC12DECB6760A7F2CBF65D9DCF18D044C2D97152C
{
};
struct GameObject_t76FEDD663AB33C991A9C9A23129337651094216F  : public Object_tC12DECB6760A7F2CBF65D9DCF18D044C2D97152C
{
};
struct MulticastDelegate_t  : public Delegate_t
{
	DelegateU5BU5D_tC5AB7E8F745616680F337909D3A8E6C722CDF771* ___delegates;
};
struct MulticastDelegate_t_marshaled_pinvoke : public Delegate_t_marshaled_pinvoke
{
	Delegate_t_marshaled_pinvoke** ___delegates;
};
struct MulticastDelegate_t_marshaled_com : public Delegate_t_marshaled_com
{
	Delegate_t_marshaled_com** ___delegates;
};
struct StreamingContext_t56760522A751890146EE45F82F866B55B7E33677 
{
	RuntimeObject* ___m_additionalContext;
	int32_t ___m_state;
};
struct StreamingContext_t56760522A751890146EE45F82F866B55B7E33677_marshaled_pinvoke
{
	Il2CppIUnknown* ___m_additionalContext;
	int32_t ___m_state;
};
struct StreamingContext_t56760522A751890146EE45F82F866B55B7E33677_marshaled_com
{
	Il2CppIUnknown* ___m_additionalContext;
	int32_t ___m_state;
};
struct SystemException_tCC48D868298F4C0705279823E34B00F4FBDB7295  : public Exception_t
{
};
struct Type_t  : public MemberInfo_t
{
	RuntimeTypeHandle_t332A452B8B6179E4469B69525D0FE82A88030F7B ____impl;
};
struct U3CReceiveCoroutineU3Ed__16_tA06BE656AE86F81DC5B7F0B971B2B0BB31692182  : public RuntimeObject
{
	int32_t ___U3CU3E1__state;
	RuntimeObject* ___U3CU3E2__current;
	ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* ___U3CdataU3E5__2;
	int32_t ___U3CtypeU3E5__3;
	RuntimeObject* ___U3CasyncU3E5__4;
};
struct Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07  : public MulticastDelegate_t
{
};
struct AsyncCallback_t7FEF460CBDCFB9C5FA2EF776984778B9A4145F4C  : public MulticastDelegate_t
{
};
struct Behaviour_t01970CFBBA658497AE30F311C447DB0440BAB7FA  : public Component_t39FBE53E5EFCF4409111FB22C15FF73717632EC3
{
};
struct BinaryFormatter_t5A79B3E3328D1B8FDE8C57D1E17668AD47A4466F  : public RuntimeObject
{
	RuntimeObject* ___m_surrogates;
	StreamingContext_t56760522A751890146EE45F82F866B55B7E33677 ___m_context;
	SerializationBinder_tB959BF0F4EF3F8611E5891A7011DD99F9FD69E2A* ___m_binder;
	int32_t ___m_typeFormat;
	int32_t ___m_assemblyFormat;
	int32_t ___m_securityLevel;
	ObjectU5BU5D_t8061030B0A12A55D5AD8652A20C922FE99450918* ___m_crossAppDomainArray;
};
struct CallBack_tB1451B9BE0D25A609A8EC77AC1EC97770F0A9854  : public MulticastDelegate_t
{
};
struct NotSupportedException_t1429765983D409BD2986508963C98D214E4EBF4A  : public SystemException_tCC48D868298F4C0705279823E34B00F4FBDB7295
{
};
struct MonoBehaviour_t532A11E69716D348D8AA7F854AFCBFCB8AD17F71  : public Behaviour_t01970CFBBA658497AE30F311C447DB0440BAB7FA
{
	CancellationTokenSource_tAAE1E0033BCFC233801F8CB4CED5C852B350CB7B* ___m_CancellationTokenSource;
};
struct NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850  : public MonoBehaviour_t532A11E69716D348D8AA7F854AFCBFCB8AD17F71
{
	Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* ___ApplicationQuitEvent;
};
struct List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B_StaticFields
{
	ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* ___s_emptyArray;
};
struct U3CPrivateImplementationDetailsU3E_t0F5473E849A5A5185A9F4C5246F0C32816C49FCA_StaticFields
{
	__StaticArrayInitTypeSizeU3D12_t1BDD2193C3F925556BCD5FF35C0AC52DDB0CAB8F ___59B7E757844D3BF9299877BD1C17451611BFBAB493374D6B18D973FDE534151A;
	__StaticArrayInitTypeSizeU3D12_t1BDD2193C3F925556BCD5FF35C0AC52DDB0CAB8F ___5B979F69B96A61586A09DD4ED26F20534C629B08732AE32FA34B6F8A0049ACDD;
	__StaticArrayInitTypeSizeU3D12_t1BDD2193C3F925556BCD5FF35C0AC52DDB0CAB8F ___7FCA397EF25DB53B2C58A05F9BBFA4E8E0685FDBC8AAF39536123447056895C0;
	__StaticArrayInitTypeSizeU3D5704_tEC43C498F430B355D53463BEBC2C912910AD27CB ___840BE974DA1F0BA52E7F591770B2DC9E8B51B68823C228028FFB39C98C25CDBE;
	__StaticArrayInitTypeSizeU3D12_t1BDD2193C3F925556BCD5FF35C0AC52DDB0CAB8F ___B257E85A5D3CAB5E738D5A0FD1A7AE96624BFE92CB7915726CBBE1518C3225CF;
	__StaticArrayInitTypeSizeU3D12_t1BDD2193C3F925556BCD5FF35C0AC52DDB0CAB8F ___B7A918F6F138CA8137025633559198B529D28CCEC5A51B005376CC69A5B83D85;
	__StaticArrayInitTypeSizeU3D3315_t649EB78E077BC9042BB09E456666135FDA09E369 ___C16BD34527F389535A3AE16610468CEA95C75084AFA4009CBD36F30FF5C8D3EB;
	__StaticArrayInitTypeSizeU3D112_t338F22B6F3CC67FDBAE2DB73218458D355AA2089 ___C84227140A8A7787B30DFF8BD5693C19AA5A430C4E89FFD0256D7F77B3FEAD82;
	__StaticArrayInitTypeSizeU3D12_t1BDD2193C3F925556BCD5FF35C0AC52DDB0CAB8F ___FC03ECB1D62767A5B31230F548FA4D4C02F01E3DA8CA1FC66C7C332EA16BF206;
};
struct Encoding_t65CDEF28CF20A7B8C92E85A4E808920C2465F095_StaticFields
{
	Encoding_t65CDEF28CF20A7B8C92E85A4E808920C2465F095* ___defaultEncoding;
	Encoding_t65CDEF28CF20A7B8C92E85A4E808920C2465F095* ___unicodeEncoding;
	Encoding_t65CDEF28CF20A7B8C92E85A4E808920C2465F095* ___bigEndianUnicode;
	Encoding_t65CDEF28CF20A7B8C92E85A4E808920C2465F095* ___utf7Encoding;
	Encoding_t65CDEF28CF20A7B8C92E85A4E808920C2465F095* ___utf8Encoding;
	Encoding_t65CDEF28CF20A7B8C92E85A4E808920C2465F095* ___utf32Encoding;
	Encoding_t65CDEF28CF20A7B8C92E85A4E808920C2465F095* ___asciiEncoding;
	Encoding_t65CDEF28CF20A7B8C92E85A4E808920C2465F095* ___latin1Encoding;
	Dictionary_2_t87EDE08B2E48F793A22DE50D6B3CC2E7EBB2DB54* ___encodings;
	RuntimeObject* ___s_InternalSyncObject;
};
struct IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484_StaticFields
{
	IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484* ___Any;
	IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484* ___Loopback;
	IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484* ___Broadcast;
	IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484* ___None;
	IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484* ___IPv6Any;
	IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484* ___IPv6Loopback;
	IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484* ___IPv6None;
};
struct NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_StaticFields
{
	Dictionary_2_t1B0AF1C2A256C9A57E3CADA363BB0053A0CDEDC3* ___m_CallBacks;
	Queue_1_t3E42C0E20A2424A3D5D25D8E7EC0B2095C9D921E* ___m_Messages;
	int32_t ___m_CurState;
	TcpClient_t753B702EE06B59897564F75CEBFB6C8AFF10BD58* ___m_Client;
	NetworkStream_tF39C3684B6D572BF47F518AD1DB1F4B12CEE4AE0* ___m_Stream;
	IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484* ___m_Address;
	int32_t ___m_Port;
	float ___m_Timer;
	bool ___Received;
};
struct SerializerFactory_t1966D5EC11BE54DCDABDBB90926D01CFF7720027_StaticFields
{
	RuntimeObject* ____Serializer;
};
struct String_t_StaticFields
{
	String_t* ___Empty;
};
struct Boolean_t09A6377A54BE2F9E6985A8149F19234FD7DDFE22_StaticFields
{
	String_t* ___TrueString;
	String_t* ___FalseString;
};
struct Enum_t2A1A94B24E3B776EEF4E5E485E290BB9D4D072E2_StaticFields
{
	CharU5BU5D_t799905CF001DD5F13F7DBB310181FC4D8B7D0AAB* ___enumSeperatorCharArray;
};
struct Stream_tF844051B786E8F7F4244DBD218D74E8617B9A2DE_StaticFields
{
	Stream_tF844051B786E8F7F4244DBD218D74E8617B9A2DE* ___Null;
};
struct Exception_t_StaticFields
{
	RuntimeObject* ___s_EDILock;
};
struct Object_tC12DECB6760A7F2CBF65D9DCF18D044C2D97152C_StaticFields
{
	int32_t ___OffsetOfInstanceIDInCPlusPlusObject;
};
struct Type_t_StaticFields
{
	Binder_t91BFCE95A7057FADF4D8A1A342AFE52872246235* ___s_defaultBinder;
	Il2CppChar ___Delimiter;
	TypeU5BU5D_t97234E1129B564EB38B8D85CAC2AD8B5B9522FFB* ___EmptyTypes;
	RuntimeObject* ___Missing;
	MemberFilter_tF644F1AE82F611B677CE1964D5A3277DDA21D553* ___FilterAttribute;
	MemberFilter_tF644F1AE82F611B677CE1964D5A3277DDA21D553* ___FilterName;
	MemberFilter_tF644F1AE82F611B677CE1964D5A3277DDA21D553* ___FilterNameIgnoreCase;
};
struct BinaryFormatter_t5A79B3E3328D1B8FDE8C57D1E17668AD47A4466F_StaticFields
{
	Dictionary_2_t8B428D684ADA214F1A90B42123A1536ED34C1FF8* ___typeNameCache;
};
struct NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850_StaticFields
{
	NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850* ____instance;
};
#ifdef __clang__
#pragma clang diagnostic pop
#endif
struct ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031  : public RuntimeArray
{
	ALIGN_FIELD (8) uint8_t m_Items[1];

	inline uint8_t GetAt(il2cpp_array_size_t index) const
	{
		IL2CPP_ARRAY_BOUNDS_CHECK(index, (uint32_t)(this)->max_length);
		return m_Items[index];
	}
	inline uint8_t* GetAddressAt(il2cpp_array_size_t index)
	{
		IL2CPP_ARRAY_BOUNDS_CHECK(index, (uint32_t)(this)->max_length);
		return m_Items + index;
	}
	inline void SetAt(il2cpp_array_size_t index, uint8_t value)
	{
		IL2CPP_ARRAY_BOUNDS_CHECK(index, (uint32_t)(this)->max_length);
		m_Items[index] = value;
	}
	inline uint8_t GetAtUnchecked(il2cpp_array_size_t index) const
	{
		return m_Items[index];
	}
	inline uint8_t* GetAddressAtUnchecked(il2cpp_array_size_t index)
	{
		return m_Items + index;
	}
	inline void SetAtUnchecked(il2cpp_array_size_t index, uint8_t value)
	{
		m_Items[index] = value;
	}
};
struct IPAddressU5BU5D_t3AEDF3B94746C9023A4549F878AA47F702C9CD0D  : public RuntimeArray
{
	ALIGN_FIELD (8) IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484* m_Items[1];

	inline IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484* GetAt(il2cpp_array_size_t index) const
	{
		IL2CPP_ARRAY_BOUNDS_CHECK(index, (uint32_t)(this)->max_length);
		return m_Items[index];
	}
	inline IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484** GetAddressAt(il2cpp_array_size_t index)
	{
		IL2CPP_ARRAY_BOUNDS_CHECK(index, (uint32_t)(this)->max_length);
		return m_Items + index;
	}
	inline void SetAt(il2cpp_array_size_t index, IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484* value)
	{
		IL2CPP_ARRAY_BOUNDS_CHECK(index, (uint32_t)(this)->max_length);
		m_Items[index] = value;
		Il2CppCodeGenWriteBarrier((void**)m_Items + index, (void*)value);
	}
	inline IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484* GetAtUnchecked(il2cpp_array_size_t index) const
	{
		return m_Items[index];
	}
	inline IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484** GetAddressAtUnchecked(il2cpp_array_size_t index)
	{
		return m_Items + index;
	}
	inline void SetAtUnchecked(il2cpp_array_size_t index, IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484* value)
	{
		m_Items[index] = value;
		Il2CppCodeGenWriteBarrier((void**)m_Items + index, (void*)value);
	}
};


IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR bool Dictionary_2_ContainsKey_m874C59716993973F0A52C848B20C70C26DB9BCF7_gshared (Dictionary_2_t514396B90715EDD83BB0470C76C2F426F9381C71* __this, int32_t ___0_key, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR RuntimeObject* Dictionary_2_get_Item_m9C4302CCAE3C1BF70D02091D0E0CED7663F18211_gshared (Dictionary_2_t514396B90715EDD83BB0470C76C2F426F9381C71* __this, int32_t ___0_key, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* List_1_ToArray_m23F8BB7CABADC11EBCAB5AB701B75F56C865BE24_gshared (List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B* __this, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void List_1_AddRange_mF51C7242A9710C837B9158D0D120549E49E4FB67_gshared (List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B* __this, RuntimeObject* ___0_collection, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void List_1__ctor_mC411581553467A7DB76C06E5E5FCA34E4EC621B9_gshared (List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B* __this, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR RuntimeObject* GameObject_AddComponent_TisRuntimeObject_m69B93700FACCF372F5753371C6E8FB780800B824_gshared (GameObject_t76FEDD663AB33C991A9C9A23129337651094216F* __this, const RuntimeMethod* method) ;

IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void Object__ctor_mE837C6B9FA8C6D5D109F4B2EC885D79919AC0EA2 (RuntimeObject* __this, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void NetworkSession_set_CurState_m9E5C56599D8E27AEEDE6A0739DAB192EC7C97C04 (int32_t ___0_value, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR String_t* String_Concat_m9E3155FB84015C823606188F53B47CB44C444991 (String_t* ___0_str0, String_t* ___1_str1, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void Debug_LogWarning_m33EF1B897E0C7C6FF538989610BFAFFEF4628CA9 (RuntimeObject* ___0_message, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void MemoryStream__ctor_m662CA0D5A0004A2E3B475FE8DCD687B654870AA2 (MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2* __this, ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* ___0_buffer, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR Encoding_t65CDEF28CF20A7B8C92E85A4E808920C2465F095* Encoding_get_UTF8_m9FA98A53CE96FD6D02982625C5246DD36C1235C9 (const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void BinaryReader__ctor_mD85F293A64917055AA78D504B87E5F7B81E4FD46 (BinaryReader_t9A6D85F0FE9AE4EBB5E8D66997DFD1D84939E158* __this, Stream_tF844051B786E8F7F4244DBD218D74E8617B9A2DE* ___0_input, Encoding_t65CDEF28CF20A7B8C92E85A4E808920C2465F095* ___1_encoding, const RuntimeMethod* method) ;
inline bool Dictionary_2_ContainsKey_m0F2609B8498FDA7E123AAC62CDAB40CDD61594FB (Dictionary_2_t1B0AF1C2A256C9A57E3CADA363BB0053A0CDEDC3* __this, int32_t ___0_key, const RuntimeMethod* method)
{
	return ((  bool (*) (Dictionary_2_t1B0AF1C2A256C9A57E3CADA363BB0053A0CDEDC3*, int32_t, const RuntimeMethod*))Dictionary_2_ContainsKey_m874C59716993973F0A52C848B20C70C26DB9BCF7_gshared)(__this, ___0_key, method);
}
inline CallBack_tB1451B9BE0D25A609A8EC77AC1EC97770F0A9854* Dictionary_2_get_Item_m8512A4C3702554252B93A90607FD582425F33C85 (Dictionary_2_t1B0AF1C2A256C9A57E3CADA363BB0053A0CDEDC3* __this, int32_t ___0_key, const RuntimeMethod* method)
{
	return ((  CallBack_tB1451B9BE0D25A609A8EC77AC1EC97770F0A9854* (*) (Dictionary_2_t1B0AF1C2A256C9A57E3CADA363BB0053A0CDEDC3*, int32_t, const RuntimeMethod*))Dictionary_2_get_Item_m9C4302CCAE3C1BF70D02091D0E0CED7663F18211_gshared)(__this, ___0_key, method);
}
IL2CPP_MANAGED_FORCE_INLINE IL2CPP_METHOD_ATTR void CallBack_Invoke_m8E4A7C1434784FC2F83B0360EE64FA1B802FE7DF_inline (CallBack_tB1451B9BE0D25A609A8EC77AC1EC97770F0A9854* __this, ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* ___0_data, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR String_t* Enum_ToString_m946B0B83C4470457D0FF555D862022C72BB55741 (RuntimeObject* __this, const RuntimeMethod* method) ;
IL2CPP_MANAGED_FORCE_INLINE IL2CPP_METHOD_ATTR int32_t NetworkSession_get_CurState_mDAEA71503DE11AAE79ACDCC3ACA2A1F654630B17_inline (const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void NotSupportedException__ctor_m1398D0CDE19B36AA3DE9392879738C1EA2439CDF (NotSupportedException_t1429765983D409BD2986508963C98D214E4EBF4A* __this, const RuntimeMethod* method) ;
inline ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* List_1_ToArray_m23F8BB7CABADC11EBCAB5AB701B75F56C865BE24 (List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B* __this, const RuntimeMethod* method)
{
	return ((  ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* (*) (List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B*, const RuntimeMethod*))List_1_ToArray_m23F8BB7CABADC11EBCAB5AB701B75F56C865BE24_gshared)(__this, method);
}
inline void List_1_AddRange_mF51C7242A9710C837B9158D0D120549E49E4FB67 (List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B* __this, RuntimeObject* ___0_collection, const RuntimeMethod* method)
{
	((  void (*) (List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B*, RuntimeObject*, const RuntimeMethod*))List_1_AddRange_mF51C7242A9710C837B9158D0D120549E49E4FB67_gshared)(__this, ___0_collection, method);
}
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* BitConverter_GetBytes_m43CB66A3347C3482B6FB2B3FD327F5327C25E18B (uint16_t ___0_value, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* BitConverter_GetBytes_m61B5DA2AFDE71BC154C7E0298759972A0A422290 (uint32_t ___0_value, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* BitConverter_GetBytes_m46CC8E040C5AB40FFDFBA8562779A3C14E95C7F7 (uint64_t ___0_value, const RuntimeMethod* method) ;
inline void List_1__ctor_mC411581553467A7DB76C06E5E5FCA34E4EC621B9 (List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B* __this, const RuntimeMethod* method)
{
	((  void (*) (List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B*, const RuntimeMethod*))List_1__ctor_mC411581553467A7DB76C06E5E5FCA34E4EC621B9_gshared)(__this, method);
}
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR Delegate_t* Delegate_Combine_m1F725AEF318BE6F0426863490691A6F4606E7D00 (Delegate_t* ___0_a, Delegate_t* ___1_b, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR Delegate_t* Delegate_Remove_m8B7DD5661308FA972E23CA1CC3FC9CEB355504E3 (Delegate_t* ___0_source, Delegate_t* ___1_value, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR bool Object_op_Implicit_m93896EF7D68FA113C42D3FE2BC6F661FC7EF514A (Object_tC12DECB6760A7F2CBF65D9DCF18D044C2D97152C* ___0_exists, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void GameObject__ctor_m37D512B05D292F954792225E6C6EEE95293A9B88 (GameObject_t76FEDD663AB33C991A9C9A23129337651094216F* __this, String_t* ___0_name, const RuntimeMethod* method) ;
inline NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850* GameObject_AddComponent_TisNetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850_m9B4A5819BD52E140749F20D7D4FDDC69D71C5793 (GameObject_t76FEDD663AB33C991A9C9A23129337651094216F* __this, const RuntimeMethod* method)
{
	return ((  NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850* (*) (GameObject_t76FEDD663AB33C991A9C9A23129337651094216F*, const RuntimeMethod*))GameObject_AddComponent_TisRuntimeObject_m69B93700FACCF372F5753371C6E8FB780800B824_gshared)(__this, method);
}
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void Object_DontDestroyOnLoad_m4B70C3AEF886C176543D1295507B6455C9DCAEA7 (Object_tC12DECB6760A7F2CBF65D9DCF18D044C2D97152C* ___0_target, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void NetworkCoroutine_add_ApplicationQuitEvent_m5EB5BD5142562C82E20D3285992E97B3E53F59AA (NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850* __this, Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* ___0_value, const RuntimeMethod* method) ;
IL2CPP_MANAGED_FORCE_INLINE IL2CPP_METHOD_ATTR void Action_Invoke_m7126A54DACA72B845424072887B5F3A51FC3808E_inline (Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* __this, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void MonoBehaviour__ctor_m592DB0105CA0BC97AA1C5F4AD27B12D68A3B7C1E (MonoBehaviour_t532A11E69716D348D8AA7F854AFCBFCB8AD17F71* __this, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR String_t* Dns_GetHostName_m9290C5F9D0B6B8F259D53F30B7A80C4D4FB77083 (const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR IPHostEntry_tAAAEB0F40DB9F28BE601B5FE7DA1D76191C94490* Dns_GetHostEntry_m08417F96132B4230D46BE63C6B36CD984362ED53 (String_t* ___0_hostNameOrAddress, const RuntimeMethod* method) ;
IL2CPP_MANAGED_FORCE_INLINE IL2CPP_METHOD_ATTR IPAddressU5BU5D_t3AEDF3B94746C9023A4549F878AA47F702C9CD0D* IPHostEntry_get_AddressList_m9D14D52EFB41C53C9C4A36D438E1333A99B7AA71_inline (IPHostEntry_tAAAEB0F40DB9F28BE601B5FE7DA1D76191C94490* __this, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR int32_t IPAddress_get_AddressFamily_m1CE4BCCE499BD70B22F9E37B3F266F9306A98C21 (IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484* __this, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR String_t* JsonMapper_ToJson_mDCAC3A222E59030B0A50266916D8022BAD97E94C (RuntimeObject* ___0_obj, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR Type_t* Object_GetType_mE10A8FC1E57F3DF29972CCBC026C2DC3942263B3 (RuntimeObject* __this, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void BinaryFormatter__ctor_m484DBB5D742624C3A8190921A85458BCECBB1705 (BinaryFormatter_t5A79B3E3328D1B8FDE8C57D1E17668AD47A4466F* __this, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void MemoryStream__ctor_m8F3BAE0B48E65BAA13C52FB020E502B3EA22CA6B (MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2* __this, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void BinaryFormatter_Serialize_mF365DA7FA76E03707336375616D757397CF2992E (BinaryFormatter_t5A79B3E3328D1B8FDE8C57D1E17668AD47A4466F* __this, Stream_tF844051B786E8F7F4244DBD218D74E8617B9A2DE* ___0_serializationStream, RuntimeObject* ___1_graph, const RuntimeMethod* method) ;
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void JsonSerializer__ctor_mE54C739BCA9214978E21631825561FFEF57F1A99 (JsonSerializer_t3D397B466D6F79993C7C5218F0DFDC1CD4258A0A* __this, const RuntimeMethod* method) ;
#ifdef __clang__
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Winvalid-offsetof"
#pragma clang diagnostic ignored "-Wunused-variable"
#endif
// Method Definition Index: 103702
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void U3CReceiveCoroutineU3Ed__16__ctor_m033A6FDDFE807BC6ED6995235D1D478B9286BDC0 (U3CReceiveCoroutineU3Ed__16_tA06BE656AE86F81DC5B7F0B971B2B0BB31692182* __this, int32_t ___0_U3CU3E1__state, const RuntimeMethod* method) 
{
	{
		Object__ctor_mE837C6B9FA8C6D5D109F4B2EC885D79919AC0EA2(__this, NULL);
		int32_t L_0 = ___0_U3CU3E1__state;
		__this->___U3CU3E1__state = L_0;
		return;
	}
}
// Method Definition Index: 103703
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void U3CReceiveCoroutineU3Ed__16_System_IDisposable_Dispose_mBAC3AC6D578C87D1807EE2719B89549D7C1F11B3 (U3CReceiveCoroutineU3Ed__16_tA06BE656AE86F81DC5B7F0B971B2B0BB31692182* __this, const RuntimeMethod* method) 
{
	{
		return;
	}
}
// Method Definition Index: 103704
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR bool U3CReceiveCoroutineU3Ed__16_MoveNext_mCD51A2362740850A3A311A143201FF75E993BA1D (U3CReceiveCoroutineU3Ed__16_tA06BE656AE86F81DC5B7F0B971B2B0BB31692182* __this, const RuntimeMethod* method) 
{
	static bool s_Il2CppMethodInitialized;
	if (!s_Il2CppMethodInitialized)
	{
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&BinaryReader_t9A6D85F0FE9AE4EBB5E8D66997DFD1D84939E158_il2cpp_TypeInfo_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031_il2cpp_TypeInfo_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&Debug_t8394C7EEAECA3689C2C9B9DE9C7166D73596276F_il2cpp_TypeInfo_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&Dictionary_2_ContainsKey_m0F2609B8498FDA7E123AAC62CDAB40CDD61594FB_RuntimeMethod_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&Dictionary_2_get_Item_m8512A4C3702554252B93A90607FD582425F33C85_RuntimeMethod_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&IAsyncResult_t7B9B5A0ECB35DCEC31B8A8122C37D687369253B5_il2cpp_TypeInfo_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&IDisposable_t030E0496B4E0E4E4F086825007979AF51F7248C5_il2cpp_TypeInfo_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2_il2cpp_TypeInfo_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&MessageType_t5089ABF1B3925FC6BC579365E41206F38B0564F1_il2cpp_TypeInfo_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&_stringLiteral819C916557EB67B36AEF8085CE85528CB82FA253);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&_stringLiteralE1C15CAFA418A0B532C8104CEB3DA2EE627252D8);
		s_Il2CppMethodInitialized = true;
	}
	bool V_0 = false;
	int32_t V_1 = 0;
	int32_t V_2 = 0;
	int32_t V_3 = 0;
	Exception_t* V_4 = NULL;
	MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2* V_5 = NULL;
	BinaryReader_t9A6D85F0FE9AE4EBB5E8D66997DFD1D84939E158* V_6 = NULL;
	Exception_t* V_7 = NULL;
	il2cpp::utils::ExceptionSupportStack<RuntimeObject*, 2> __active_exceptions;
	{
		int32_t L_0 = __this->___U3CU3E1__state;
		V_1 = L_0;
		int32_t L_1 = V_1;
		switch (L_1)
		{
			case 0:
			{
				goto IL_001b;
			}
			case 1:
			{
				goto IL_0068;
			}
			case 2:
			{
				goto IL_0172;
			}
		}
	}
	{
		return (bool)0;
	}

IL_001b:
	{
		__this->___U3CU3E1__state = (-1);
		goto IL_0247;
	}

IL_0027:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:170>
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_2 = (ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031*)(ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031*)SZArrayNew(ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031_il2cpp_TypeInfo_var, (uint32_t)4);
		__this->___U3CdataU3E5__2 = L_2;
		Il2CppCodeGenWriteBarrier((void**)(&__this->___U3CdataU3E5__2), (void*)L_2);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:174>
		V_3 = 0;
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:176>
		il2cpp_codegen_runtime_class_init_inline(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var);
		NetworkStream_tF39C3684B6D572BF47F518AD1DB1F4B12CEE4AE0* L_3 = ((NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_StaticFields*)il2cpp_codegen_static_fields_for(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var))->___m_Stream;
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_4 = __this->___U3CdataU3E5__2;
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_5 = __this->___U3CdataU3E5__2;
		NullCheck(L_5);
		NullCheck(L_3);
		RuntimeObject* L_6;
		L_6 = VirtualFuncInvoker5< RuntimeObject*, ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031*, int32_t, int32_t, AsyncCallback_t7FEF460CBDCFB9C5FA2EF776984778B9A4145F4C*, RuntimeObject* >::Invoke(22, L_3, L_4, 0, ((int32_t)(((RuntimeArray*)L_5)->max_length)), (AsyncCallback_t7FEF460CBDCFB9C5FA2EF776984778B9A4145F4C*)NULL, NULL);
		__this->___U3CasyncU3E5__4 = L_6;
		Il2CppCodeGenWriteBarrier((void**)(&__this->___U3CasyncU3E5__4), (void*)L_6);
		goto IL_006f;
	}

IL_0058:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:179>
		__this->___U3CU3E2__current = NULL;
		Il2CppCodeGenWriteBarrier((void**)(&__this->___U3CU3E2__current), (void*)NULL);
		__this->___U3CU3E1__state = 1;
		return (bool)1;
	}

IL_0068:
	{
		__this->___U3CU3E1__state = (-1);
	}

IL_006f:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:177>
		RuntimeObject* L_7 = __this->___U3CasyncU3E5__4;
		NullCheck(L_7);
		bool L_8;
		L_8 = InterfaceFuncInvoker0< bool >::Invoke(0, IAsyncResult_t7B9B5A0ECB35DCEC31B8A8122C37D687369253B5_il2cpp_TypeInfo_var, L_7);
		if (!L_8)
		{
			goto IL_0058;
		}
	}
	{
	}
	try
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:183>
		il2cpp_codegen_runtime_class_init_inline(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var);
		NetworkStream_tF39C3684B6D572BF47F518AD1DB1F4B12CEE4AE0* L_9 = ((NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_StaticFields*)il2cpp_codegen_static_fields_for(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var))->___m_Stream;
		RuntimeObject* L_10 = __this->___U3CasyncU3E5__4;
		NullCheck(L_9);
		int32_t L_11;
		L_11 = VirtualFuncInvoker1< int32_t, RuntimeObject* >::Invoke(23, L_9, L_10);
		V_3 = L_11;
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:184>
		goto IL_00b5;
	}
	catch(Il2CppExceptionWrapper& e)
	{
		if(il2cpp_codegen_class_is_assignable_from (((RuntimeClass*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&Exception_t_il2cpp_TypeInfo_var)), il2cpp_codegen_object_class(e.ex)))
		{
			IL2CPP_PUSH_ACTIVE_EXCEPTION(e.ex);
			goto CATCH_0090;
		}
		throw e;
	}

CATCH_0090:
	{
		Exception_t* L_12 = ((Exception_t*)IL2CPP_GET_ACTIVE_EXCEPTION(Exception_t*));;
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:185>
		V_4 = L_12;
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:187>
		il2cpp_codegen_runtime_class_init_inline(((RuntimeClass*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var)));
		NetworkSession_set_CurState_m9E5C56599D8E27AEEDE6A0739DAB192EC7C97C04(0, NULL);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:188>
		Exception_t* L_13 = V_4;
		NullCheck(L_13);
		String_t* L_14;
		L_14 = VirtualFuncInvoker0< String_t* >::Invoke(5, L_13);
		String_t* L_15;
		L_15 = String_Concat_m9E3155FB84015C823606188F53B47CB44C444991(((String_t*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&_stringLiteral7366CFF560A2BF939839C21777357164A9E0A9E0)), L_14, NULL);
		il2cpp_codegen_runtime_class_init_inline(((RuntimeClass*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&Debug_t8394C7EEAECA3689C2C9B9DE9C7166D73596276F_il2cpp_TypeInfo_var)));
		Debug_LogWarning_m33EF1B897E0C7C6FF538989610BFAFFEF4628CA9(L_15, NULL);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:189>
		V_0 = (bool)0;
		IL2CPP_POP_ACTIVE_EXCEPTION(Exception_t*);
		goto IL_0254;
	}

IL_00b5:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:191>
		int32_t L_16 = V_3;
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_17 = __this->___U3CdataU3E5__2;
		NullCheck(L_17);
		if ((((int32_t)L_16) >= ((int32_t)((int32_t)(((RuntimeArray*)L_17)->max_length)))))
		{
			goto IL_00d2;
		}
	}
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:193>
		il2cpp_codegen_runtime_class_init_inline(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var);
		NetworkSession_set_CurState_m9E5C56599D8E27AEEDE6A0739DAB192EC7C97C04(0, NULL);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:194>
		il2cpp_codegen_runtime_class_init_inline(Debug_t8394C7EEAECA3689C2C9B9DE9C7166D73596276F_il2cpp_TypeInfo_var);
		Debug_LogWarning_m33EF1B897E0C7C6FF538989610BFAFFEF4628CA9(_stringLiteralE1C15CAFA418A0B532C8104CEB3DA2EE627252D8, NULL);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:195>
		return (bool)0;
	}

IL_00d2:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:198>
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_18 = __this->___U3CdataU3E5__2;
		MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2* L_19 = (MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2*)il2cpp_codegen_object_new(MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2_il2cpp_TypeInfo_var);
		MemoryStream__ctor_m662CA0D5A0004A2E3B475FE8DCD687B654870AA2(L_19, L_18, NULL);
		V_5 = L_19;
	}
	{
		auto __finallyBlock = il2cpp::utils::Finally([&]
		{

FINALLY_011c:
			{
				{
					MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2* L_20 = V_5;
					if (!L_20)
					{
						goto IL_0127;
					}
				}
				{
					MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2* L_21 = V_5;
					NullCheck(L_21);
					InterfaceActionInvoker0::Invoke(0, IDisposable_t030E0496B4E0E4E4F086825007979AF51F7248C5_il2cpp_TypeInfo_var, L_21);
				}

IL_0127:
				{
					return;
				}
			}
		});
		try
		{
			{
				//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:200>
				MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2* L_22 = V_5;
				Encoding_t65CDEF28CF20A7B8C92E85A4E808920C2465F095* L_23;
				L_23 = Encoding_get_UTF8_m9FA98A53CE96FD6D02982625C5246DD36C1235C9(NULL);
				BinaryReader_t9A6D85F0FE9AE4EBB5E8D66997DFD1D84939E158* L_24 = (BinaryReader_t9A6D85F0FE9AE4EBB5E8D66997DFD1D84939E158*)il2cpp_codegen_object_new(BinaryReader_t9A6D85F0FE9AE4EBB5E8D66997DFD1D84939E158_il2cpp_TypeInfo_var);
				BinaryReader__ctor_mD85F293A64917055AA78D504B87E5F7B81E4FD46(L_24, L_22, L_23, NULL);
				V_6 = L_24;
			}
			try
			{
				//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:203>
				BinaryReader_t9A6D85F0FE9AE4EBB5E8D66997DFD1D84939E158* L_25 = V_6;
				NullCheck(L_25);
				uint16_t L_26;
				L_26 = VirtualFuncInvoker0< uint16_t >::Invoke(14, L_25);
				V_2 = L_26;
				//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:204>
				BinaryReader_t9A6D85F0FE9AE4EBB5E8D66997DFD1D84939E158* L_27 = V_6;
				NullCheck(L_27);
				uint16_t L_28;
				L_28 = VirtualFuncInvoker0< uint16_t >::Invoke(14, L_27);
				__this->___U3CtypeU3E5__3 = L_28;
				//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:205>
				goto IL_0128;
			}
			catch(Il2CppExceptionWrapper& e)
			{
				if(il2cpp_codegen_class_is_assignable_from (((RuntimeClass*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&Exception_t_il2cpp_TypeInfo_var)), il2cpp_codegen_object_class(e.ex)))
				{
					IL2CPP_PUSH_ACTIVE_EXCEPTION(e.ex);
					goto CATCH_0104_1;
				}
				throw e;
			}

CATCH_0104_1:
			{
				Exception_t* L_29 = ((Exception_t*)IL2CPP_GET_ACTIVE_EXCEPTION(Exception_t*));;
				//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:206>
				//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:208>
				il2cpp_codegen_runtime_class_init_inline(((RuntimeClass*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var)));
				NetworkSession_set_CurState_m9E5C56599D8E27AEEDE6A0739DAB192EC7C97C04(0, NULL);
				//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:209>
				il2cpp_codegen_runtime_class_init_inline(((RuntimeClass*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&Debug_t8394C7EEAECA3689C2C9B9DE9C7166D73596276F_il2cpp_TypeInfo_var)));
				Debug_LogWarning_m33EF1B897E0C7C6FF538989610BFAFFEF4628CA9(((String_t*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&_stringLiteralE1C15CAFA418A0B532C8104CEB3DA2EE627252D8)), NULL);
				//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:210>
				V_0 = (bool)0;
				IL2CPP_POP_ACTIVE_EXCEPTION(Exception_t*);
				goto IL_0254;
			}
		}
		catch(Il2CppExceptionWrapper& e)
		{
			__finallyBlock.StoreException(e.ex);
		}
	}

IL_0128:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:214>
		int32_t L_30 = V_2;
		if ((((int32_t)((int32_t)il2cpp_codegen_subtract(L_30, 4))) <= ((int32_t)0)))
		{
			goto IL_01dc;
		}
	}
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:216>
		int32_t L_31 = V_2;
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_32 = (ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031*)(ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031*)SZArrayNew(ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031_il2cpp_TypeInfo_var, (uint32_t)((int32_t)il2cpp_codegen_subtract(L_31, 4)));
		__this->___U3CdataU3E5__2 = L_32;
		Il2CppCodeGenWriteBarrier((void**)(&__this->___U3CdataU3E5__2), (void*)L_32);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:217>
		il2cpp_codegen_runtime_class_init_inline(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var);
		NetworkStream_tF39C3684B6D572BF47F518AD1DB1F4B12CEE4AE0* L_33 = ((NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_StaticFields*)il2cpp_codegen_static_fields_for(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var))->___m_Stream;
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_34 = __this->___U3CdataU3E5__2;
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_35 = __this->___U3CdataU3E5__2;
		NullCheck(L_35);
		NullCheck(L_33);
		RuntimeObject* L_36;
		L_36 = VirtualFuncInvoker5< RuntimeObject*, ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031*, int32_t, int32_t, AsyncCallback_t7FEF460CBDCFB9C5FA2EF776984778B9A4145F4C*, RuntimeObject* >::Invoke(22, L_33, L_34, 0, ((int32_t)(((RuntimeArray*)L_35)->max_length)), (AsyncCallback_t7FEF460CBDCFB9C5FA2EF776984778B9A4145F4C*)NULL, NULL);
		__this->___U3CasyncU3E5__4 = L_36;
		Il2CppCodeGenWriteBarrier((void**)(&__this->___U3CasyncU3E5__4), (void*)L_36);
		goto IL_0179;
	}

IL_0162:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:220>
		__this->___U3CU3E2__current = NULL;
		Il2CppCodeGenWriteBarrier((void**)(&__this->___U3CU3E2__current), (void*)NULL);
		__this->___U3CU3E1__state = 2;
		return (bool)1;
	}

IL_0172:
	{
		__this->___U3CU3E1__state = (-1);
	}

IL_0179:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:218>
		RuntimeObject* L_37 = __this->___U3CasyncU3E5__4;
		NullCheck(L_37);
		bool L_38;
		L_38 = InterfaceFuncInvoker0< bool >::Invoke(0, IAsyncResult_t7B9B5A0ECB35DCEC31B8A8122C37D687369253B5_il2cpp_TypeInfo_var, L_37);
		if (!L_38)
		{
			goto IL_0162;
		}
	}
	{
	}
	try
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:224>
		il2cpp_codegen_runtime_class_init_inline(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var);
		NetworkStream_tF39C3684B6D572BF47F518AD1DB1F4B12CEE4AE0* L_39 = ((NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_StaticFields*)il2cpp_codegen_static_fields_for(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var))->___m_Stream;
		RuntimeObject* L_40 = __this->___U3CasyncU3E5__4;
		NullCheck(L_39);
		int32_t L_41;
		L_41 = VirtualFuncInvoker1< int32_t, RuntimeObject* >::Invoke(23, L_39, L_40);
		V_3 = L_41;
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:225>
		goto IL_01bf;
	}
	catch(Il2CppExceptionWrapper& e)
	{
		if(il2cpp_codegen_class_is_assignable_from (((RuntimeClass*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&Exception_t_il2cpp_TypeInfo_var)), il2cpp_codegen_object_class(e.ex)))
		{
			IL2CPP_PUSH_ACTIVE_EXCEPTION(e.ex);
			goto CATCH_019a;
		}
		throw e;
	}

CATCH_019a:
	{
		Exception_t* L_42 = ((Exception_t*)IL2CPP_GET_ACTIVE_EXCEPTION(Exception_t*));;
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:226>
		V_7 = L_42;
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:228>
		il2cpp_codegen_runtime_class_init_inline(((RuntimeClass*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var)));
		NetworkSession_set_CurState_m9E5C56599D8E27AEEDE6A0739DAB192EC7C97C04(0, NULL);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:229>
		Exception_t* L_43 = V_7;
		NullCheck(L_43);
		String_t* L_44;
		L_44 = VirtualFuncInvoker0< String_t* >::Invoke(5, L_43);
		String_t* L_45;
		L_45 = String_Concat_m9E3155FB84015C823606188F53B47CB44C444991(((String_t*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&_stringLiteral7366CFF560A2BF939839C21777357164A9E0A9E0)), L_44, NULL);
		il2cpp_codegen_runtime_class_init_inline(((RuntimeClass*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&Debug_t8394C7EEAECA3689C2C9B9DE9C7166D73596276F_il2cpp_TypeInfo_var)));
		Debug_LogWarning_m33EF1B897E0C7C6FF538989610BFAFFEF4628CA9(L_45, NULL);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:230>
		V_0 = (bool)0;
		IL2CPP_POP_ACTIVE_EXCEPTION(Exception_t*);
		goto IL_0254;
	}

IL_01bf:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:232>
		int32_t L_46 = V_3;
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_47 = __this->___U3CdataU3E5__2;
		NullCheck(L_47);
		if ((((int32_t)L_46) >= ((int32_t)((int32_t)(((RuntimeArray*)L_47)->max_length)))))
		{
			goto IL_01ea;
		}
	}
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:234>
		il2cpp_codegen_runtime_class_init_inline(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var);
		NetworkSession_set_CurState_m9E5C56599D8E27AEEDE6A0739DAB192EC7C97C04(0, NULL);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:235>
		il2cpp_codegen_runtime_class_init_inline(Debug_t8394C7EEAECA3689C2C9B9DE9C7166D73596276F_il2cpp_TypeInfo_var);
		Debug_LogWarning_m33EF1B897E0C7C6FF538989610BFAFFEF4628CA9(_stringLiteralE1C15CAFA418A0B532C8104CEB3DA2EE627252D8, NULL);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:236>
		return (bool)0;
	}

IL_01dc:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:241>
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_48 = (ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031*)(ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031*)SZArrayNew(ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031_il2cpp_TypeInfo_var, (uint32_t)0);
		__this->___U3CdataU3E5__2 = L_48;
		Il2CppCodeGenWriteBarrier((void**)(&__this->___U3CdataU3E5__2), (void*)L_48);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:242>
		V_3 = 0;
	}

IL_01ea:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:245>
		il2cpp_codegen_runtime_class_init_inline(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var);
		Dictionary_2_t1B0AF1C2A256C9A57E3CADA363BB0053A0CDEDC3* L_49 = ((NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_StaticFields*)il2cpp_codegen_static_fields_for(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var))->___m_CallBacks;
		int32_t L_50 = __this->___U3CtypeU3E5__3;
		NullCheck(L_49);
		bool L_51;
		L_51 = Dictionary_2_ContainsKey_m0F2609B8498FDA7E123AAC62CDAB40CDD61594FB(L_49, L_50, Dictionary_2_ContainsKey_m0F2609B8498FDA7E123AAC62CDAB40CDD61594FB_RuntimeMethod_var);
		if (!L_51)
		{
			goto IL_0219;
		}
	}
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:247>
		il2cpp_codegen_runtime_class_init_inline(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var);
		Dictionary_2_t1B0AF1C2A256C9A57E3CADA363BB0053A0CDEDC3* L_52 = ((NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_StaticFields*)il2cpp_codegen_static_fields_for(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var))->___m_CallBacks;
		int32_t L_53 = __this->___U3CtypeU3E5__3;
		NullCheck(L_52);
		CallBack_tB1451B9BE0D25A609A8EC77AC1EC97770F0A9854* L_54;
		L_54 = Dictionary_2_get_Item_m8512A4C3702554252B93A90607FD582425F33C85(L_52, L_53, Dictionary_2_get_Item_m8512A4C3702554252B93A90607FD582425F33C85_RuntimeMethod_var);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:248>
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_55 = __this->___U3CdataU3E5__2;
		NullCheck(L_54);
		CallBack_Invoke_m8E4A7C1434784FC2F83B0360EE64FA1B802FE7DF_inline(L_54, L_55, NULL);
		goto IL_0239;
	}

IL_0219:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:252>
		int32_t* L_56 = (int32_t*)(&__this->___U3CtypeU3E5__3);
		Il2CppFakeBox<int32_t> L_57(MessageType_t5089ABF1B3925FC6BC579365E41206F38B0564F1_il2cpp_TypeInfo_var, L_56);
		String_t* L_58;
		L_58 = Enum_ToString_m946B0B83C4470457D0FF555D862022C72BB55741((Enum_t2A1A94B24E3B776EEF4E5E485E290BB9D4D072E2*)(&L_57), NULL);
		String_t* L_59;
		L_59 = String_Concat_m9E3155FB84015C823606188F53B47CB44C444991(_stringLiteral819C916557EB67B36AEF8085CE85528CB82FA253, L_58, NULL);
		il2cpp_codegen_runtime_class_init_inline(Debug_t8394C7EEAECA3689C2C9B9DE9C7166D73596276F_il2cpp_TypeInfo_var);
		Debug_LogWarning_m33EF1B897E0C7C6FF538989610BFAFFEF4628CA9(L_59, NULL);
	}

IL_0239:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:254>
		__this->___U3CdataU3E5__2 = (ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031*)NULL;
		Il2CppCodeGenWriteBarrier((void**)(&__this->___U3CdataU3E5__2), (void*)(ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031*)NULL);
		__this->___U3CasyncU3E5__4 = (RuntimeObject*)NULL;
		Il2CppCodeGenWriteBarrier((void**)(&__this->___U3CasyncU3E5__4), (void*)(RuntimeObject*)NULL);
	}

IL_0247:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:168>
		il2cpp_codegen_runtime_class_init_inline(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var);
		int32_t L_60;
		L_60 = NetworkSession_get_CurState_mDAEA71503DE11AAE79ACDCC3ACA2A1F654630B17_inline(NULL);
		if ((((int32_t)L_60) == ((int32_t)1)))
		{
			goto IL_0027;
		}
	}
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:255>
		return (bool)0;
	}

IL_0254:
	{
		bool L_61 = V_0;
		return L_61;
	}
}
// Method Definition Index: 103705
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR RuntimeObject* U3CReceiveCoroutineU3Ed__16_System_Collections_Generic_IEnumeratorU3CSystem_ObjectU3E_get_Current_mD71E54B9741C96B5993DC03D0530750A83E2ECB5 (U3CReceiveCoroutineU3Ed__16_tA06BE656AE86F81DC5B7F0B971B2B0BB31692182* __this, const RuntimeMethod* method) 
{
	{
		RuntimeObject* L_0 = __this->___U3CU3E2__current;
		return L_0;
	}
}
// Method Definition Index: 103706
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void U3CReceiveCoroutineU3Ed__16_System_Collections_IEnumerator_Reset_m917CAD9EFDF320D1B3546937788E59DEBBBF03AD (U3CReceiveCoroutineU3Ed__16_tA06BE656AE86F81DC5B7F0B971B2B0BB31692182* __this, const RuntimeMethod* method) 
{
	{
		NotSupportedException_t1429765983D409BD2986508963C98D214E4EBF4A* L_0 = (NotSupportedException_t1429765983D409BD2986508963C98D214E4EBF4A*)il2cpp_codegen_object_new(((RuntimeClass*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&NotSupportedException_t1429765983D409BD2986508963C98D214E4EBF4A_il2cpp_TypeInfo_var)));
		NotSupportedException__ctor_m1398D0CDE19B36AA3DE9392879738C1EA2439CDF(L_0, NULL);
		IL2CPP_RAISE_MANAGED_EXCEPTION(L_0, ((RuntimeMethod*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&U3CReceiveCoroutineU3Ed__16_System_Collections_IEnumerator_Reset_m917CAD9EFDF320D1B3546937788E59DEBBBF03AD_RuntimeMethod_var)));
	}
}
// Method Definition Index: 103707
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR RuntimeObject* U3CReceiveCoroutineU3Ed__16_System_Collections_IEnumerator_get_Current_m6D7DE23159588CE5A9E53A7CEC21A2FFC3235275 (U3CReceiveCoroutineU3Ed__16_tA06BE656AE86F81DC5B7F0B971B2B0BB31692182* __this, const RuntimeMethod* method) 
{
	{
		RuntimeObject* L_0 = __this->___U3CU3E2__current;
		return L_0;
	}
}
#ifdef __clang__
#pragma clang diagnostic pop
#endif
#ifdef __clang__
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Winvalid-offsetof"
#pragma clang diagnostic ignored "-Wunused-variable"
#endif
// Method Definition Index: 103708
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void U3CWriteCoroutineU3Ed__17__ctor_m72F265B21C88E949DDAAF04700CF6EAEE9A1EEA0 (U3CWriteCoroutineU3Ed__17_t82193E466226D5C5CD2374101D3558F5366E2DD9* __this, int32_t ___0_U3CU3E1__state, const RuntimeMethod* method) 
{
	{
		Object__ctor_mE837C6B9FA8C6D5D109F4B2EC885D79919AC0EA2(__this, NULL);
		int32_t L_0 = ___0_U3CU3E1__state;
		__this->___U3CU3E1__state = L_0;
		return;
	}
}
// Method Definition Index: 103709
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void U3CWriteCoroutineU3Ed__17_System_IDisposable_Dispose_m028A0B77F0B98A70908C1F93A79CF81FE230BCAA (U3CWriteCoroutineU3Ed__17_t82193E466226D5C5CD2374101D3558F5366E2DD9* __this, const RuntimeMethod* method) 
{
	{
		return;
	}
}
// Method Definition Index: 103710
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR bool U3CWriteCoroutineU3Ed__17_MoveNext_mA4E68161A4A12384EDFA375FAEED187A1B368180 (U3CWriteCoroutineU3Ed__17_t82193E466226D5C5CD2374101D3558F5366E2DD9* __this, const RuntimeMethod* method) 
{
	static bool s_Il2CppMethodInitialized;
	if (!s_Il2CppMethodInitialized)
	{
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&Debug_t8394C7EEAECA3689C2C9B9DE9C7166D73596276F_il2cpp_TypeInfo_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&IAsyncResult_t7B9B5A0ECB35DCEC31B8A8122C37D687369253B5_il2cpp_TypeInfo_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&_stringLiteral53A1E77DB6EE0A786991D6A5884FC4FA07BB7299);
		s_Il2CppMethodInitialized = true;
	}
	int32_t V_0 = 0;
	Exception_t* V_1 = NULL;
	il2cpp::utils::ExceptionSupportStack<RuntimeObject*, 1> __active_exceptions;
	{
		int32_t L_0 = __this->___U3CU3E1__state;
		V_0 = L_0;
		int32_t L_1 = V_0;
		if (!L_1)
		{
			goto IL_0010;
		}
	}
	{
		int32_t L_2 = V_0;
		if ((((int32_t)L_2) == ((int32_t)1)))
		{
			goto IL_0065;
		}
	}
	{
		return (bool)0;
	}

IL_0010:
	{
		__this->___U3CU3E1__state = (-1);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:262>
		il2cpp_codegen_runtime_class_init_inline(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var);
		int32_t L_3;
		L_3 = NetworkSession_get_CurState_mDAEA71503DE11AAE79ACDCC3ACA2A1F654630B17_inline(NULL);
		if ((!(((uint32_t)L_3) == ((uint32_t)1))))
		{
			goto IL_0026;
		}
	}
	{
		il2cpp_codegen_runtime_class_init_inline(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var);
		NetworkStream_tF39C3684B6D572BF47F518AD1DB1F4B12CEE4AE0* L_4 = ((NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_StaticFields*)il2cpp_codegen_static_fields_for(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var))->___m_Stream;
		if (L_4)
		{
			goto IL_0032;
		}
	}

IL_0026:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:264>
		il2cpp_codegen_runtime_class_init_inline(Debug_t8394C7EEAECA3689C2C9B9DE9C7166D73596276F_il2cpp_TypeInfo_var);
		Debug_LogWarning_m33EF1B897E0C7C6FF538989610BFAFFEF4628CA9(_stringLiteral53A1E77DB6EE0A786991D6A5884FC4FA07BB7299, NULL);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:265>
		return (bool)0;
	}

IL_0032:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:268>
		il2cpp_codegen_runtime_class_init_inline(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var);
		NetworkStream_tF39C3684B6D572BF47F518AD1DB1F4B12CEE4AE0* L_5 = ((NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_StaticFields*)il2cpp_codegen_static_fields_for(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var))->___m_Stream;
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_6 = __this->___data;
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_7 = __this->___data;
		NullCheck(L_7);
		NullCheck(L_5);
		RuntimeObject* L_8;
		L_8 = VirtualFuncInvoker5< RuntimeObject*, ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031*, int32_t, int32_t, AsyncCallback_t7FEF460CBDCFB9C5FA2EF776984778B9A4145F4C*, RuntimeObject* >::Invoke(26, L_5, L_6, 0, ((int32_t)(((RuntimeArray*)L_7)->max_length)), (AsyncCallback_t7FEF460CBDCFB9C5FA2EF776984778B9A4145F4C*)NULL, NULL);
		__this->___U3CasyncU3E5__2 = L_8;
		Il2CppCodeGenWriteBarrier((void**)(&__this->___U3CasyncU3E5__2), (void*)L_8);
		goto IL_006c;
	}

IL_0055:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:271>
		__this->___U3CU3E2__current = NULL;
		Il2CppCodeGenWriteBarrier((void**)(&__this->___U3CU3E2__current), (void*)NULL);
		__this->___U3CU3E1__state = 1;
		return (bool)1;
	}

IL_0065:
	{
		__this->___U3CU3E1__state = (-1);
	}

IL_006c:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:269>
		RuntimeObject* L_9 = __this->___U3CasyncU3E5__2;
		NullCheck(L_9);
		bool L_10;
		L_10 = InterfaceFuncInvoker0< bool >::Invoke(0, IAsyncResult_t7B9B5A0ECB35DCEC31B8A8122C37D687369253B5_il2cpp_TypeInfo_var, L_9);
		if (!L_10)
		{
			goto IL_0055;
		}
	}
	{
	}
	try
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:275>
		il2cpp_codegen_runtime_class_init_inline(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var);
		NetworkStream_tF39C3684B6D572BF47F518AD1DB1F4B12CEE4AE0* L_11 = ((NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_StaticFields*)il2cpp_codegen_static_fields_for(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var))->___m_Stream;
		RuntimeObject* L_12 = __this->___U3CasyncU3E5__2;
		NullCheck(L_11);
		VirtualActionInvoker1< RuntimeObject* >::Invoke(27, L_11, L_12);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:276>
		goto IL_00aa;
	}
	catch(Il2CppExceptionWrapper& e)
	{
		if(il2cpp_codegen_class_is_assignable_from (((RuntimeClass*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&Exception_t_il2cpp_TypeInfo_var)), il2cpp_codegen_object_class(e.ex)))
		{
			IL2CPP_PUSH_ACTIVE_EXCEPTION(e.ex);
			goto CATCH_008c;
		}
		throw e;
	}

CATCH_008c:
	{
		Exception_t* L_13 = ((Exception_t*)IL2CPP_GET_ACTIVE_EXCEPTION(Exception_t*));;
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:277>
		V_1 = L_13;
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:279>
		il2cpp_codegen_runtime_class_init_inline(((RuntimeClass*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var)));
		NetworkSession_set_CurState_m9E5C56599D8E27AEEDE6A0739DAB192EC7C97C04(0, NULL);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:280>
		Exception_t* L_14 = V_1;
		NullCheck(L_14);
		String_t* L_15;
		L_15 = VirtualFuncInvoker0< String_t* >::Invoke(5, L_14);
		String_t* L_16;
		L_16 = String_Concat_m9E3155FB84015C823606188F53B47CB44C444991(((String_t*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&_stringLiteral4E571F4687F61C4883583F1184A99F6B82B31A34)), L_15, NULL);
		il2cpp_codegen_runtime_class_init_inline(((RuntimeClass*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&Debug_t8394C7EEAECA3689C2C9B9DE9C7166D73596276F_il2cpp_TypeInfo_var)));
		Debug_LogWarning_m33EF1B897E0C7C6FF538989610BFAFFEF4628CA9(L_16, NULL);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:281>
		IL2CPP_POP_ACTIVE_EXCEPTION(Exception_t*);
		goto IL_00aa;
	}

IL_00aa:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:282>
		return (bool)0;
	}
}
// Method Definition Index: 103711
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR RuntimeObject* U3CWriteCoroutineU3Ed__17_System_Collections_Generic_IEnumeratorU3CSystem_ObjectU3E_get_Current_mA38D5E8223A2D5884A88F7DD5FCE714C5EBB93EE (U3CWriteCoroutineU3Ed__17_t82193E466226D5C5CD2374101D3558F5366E2DD9* __this, const RuntimeMethod* method) 
{
	{
		RuntimeObject* L_0 = __this->___U3CU3E2__current;
		return L_0;
	}
}
// Method Definition Index: 103712
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void U3CWriteCoroutineU3Ed__17_System_Collections_IEnumerator_Reset_mA2A583B2C58CA51FA6B0ECA068AD0F24096314BD (U3CWriteCoroutineU3Ed__17_t82193E466226D5C5CD2374101D3558F5366E2DD9* __this, const RuntimeMethod* method) 
{
	{
		NotSupportedException_t1429765983D409BD2986508963C98D214E4EBF4A* L_0 = (NotSupportedException_t1429765983D409BD2986508963C98D214E4EBF4A*)il2cpp_codegen_object_new(((RuntimeClass*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&NotSupportedException_t1429765983D409BD2986508963C98D214E4EBF4A_il2cpp_TypeInfo_var)));
		NotSupportedException__ctor_m1398D0CDE19B36AA3DE9392879738C1EA2439CDF(L_0, NULL);
		IL2CPP_RAISE_MANAGED_EXCEPTION(L_0, ((RuntimeMethod*)il2cpp_codegen_initialize_runtime_metadata_inline((uintptr_t*)&U3CWriteCoroutineU3Ed__17_System_Collections_IEnumerator_Reset_mA2A583B2C58CA51FA6B0ECA068AD0F24096314BD_RuntimeMethod_var)));
	}
}
// Method Definition Index: 103713
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR RuntimeObject* U3CWriteCoroutineU3Ed__17_System_Collections_IEnumerator_get_Current_mAD7C6BB002756BB0C88049413DE3990BF4918B9B (U3CWriteCoroutineU3Ed__17_t82193E466226D5C5CD2374101D3558F5366E2DD9* __this, const RuntimeMethod* method) 
{
	{
		RuntimeObject* L_0 = __this->___U3CU3E2__current;
		return L_0;
	}
}
#ifdef __clang__
#pragma clang diagnostic pop
#endif
#ifdef __clang__
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Winvalid-offsetof"
#pragma clang diagnostic ignored "-Wunused-variable"
#endif
// Method Definition Index: 103714
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* MessagePacker_get_Package_m7D127B4D2EC9A3A749A6CB08BC60C08DA2A9A7D0 (MessagePacker_t8B376022B6293642547D21747B5A836A279FCE7C* __this, const RuntimeMethod* method) 
{
	static bool s_Il2CppMethodInitialized;
	if (!s_Il2CppMethodInitialized)
	{
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&List_1_ToArray_m23F8BB7CABADC11EBCAB5AB701B75F56C865BE24_RuntimeMethod_var);
		s_Il2CppMethodInitialized = true;
	}
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/MessagePacker.cs:16>
		List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B* L_0 = __this->___bytes;
		NullCheck(L_0);
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_1;
		L_1 = List_1_ToArray_m23F8BB7CABADC11EBCAB5AB701B75F56C865BE24(L_0, List_1_ToArray_m23F8BB7CABADC11EBCAB5AB701B75F56C865BE24_RuntimeMethod_var);
		return L_1;
	}
}
// Method Definition Index: 103715
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR MessagePacker_t8B376022B6293642547D21747B5A836A279FCE7C* MessagePacker_Add_m2A9392F87131307512DD7954FBCBE2597B7918E8 (MessagePacker_t8B376022B6293642547D21747B5A836A279FCE7C* __this, ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* ___0_data, const RuntimeMethod* method) 
{
	static bool s_Il2CppMethodInitialized;
	if (!s_Il2CppMethodInitialized)
	{
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&List_1_AddRange_mF51C7242A9710C837B9158D0D120549E49E4FB67_RuntimeMethod_var);
		s_Il2CppMethodInitialized = true;
	}
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/MessagePacker.cs:24>
		List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B* L_0 = __this->___bytes;
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_1 = ___0_data;
		NullCheck(L_0);
		List_1_AddRange_mF51C7242A9710C837B9158D0D120549E49E4FB67(L_0, (RuntimeObject*)L_1, List_1_AddRange_mF51C7242A9710C837B9158D0D120549E49E4FB67_RuntimeMethod_var);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/MessagePacker.cs:25>
		return __this;
	}
}
// Method Definition Index: 103716
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR MessagePacker_t8B376022B6293642547D21747B5A836A279FCE7C* MessagePacker_Add_mFA344CF8381DFBBDB5EBF4F751715ECA21DF88B9 (MessagePacker_t8B376022B6293642547D21747B5A836A279FCE7C* __this, uint16_t ___0_value, const RuntimeMethod* method) 
{
	static bool s_Il2CppMethodInitialized;
	if (!s_Il2CppMethodInitialized)
	{
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&List_1_AddRange_mF51C7242A9710C837B9158D0D120549E49E4FB67_RuntimeMethod_var);
		s_Il2CppMethodInitialized = true;
	}
	ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* V_0 = NULL;
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/MessagePacker.cs:33>
		uint16_t L_0 = ___0_value;
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_1;
		L_1 = BitConverter_GetBytes_m43CB66A3347C3482B6FB2B3FD327F5327C25E18B(L_0, NULL);
		V_0 = L_1;
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/MessagePacker.cs:34>
		List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B* L_2 = __this->___bytes;
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_3 = V_0;
		NullCheck(L_2);
		List_1_AddRange_mF51C7242A9710C837B9158D0D120549E49E4FB67(L_2, (RuntimeObject*)L_3, List_1_AddRange_mF51C7242A9710C837B9158D0D120549E49E4FB67_RuntimeMethod_var);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/MessagePacker.cs:35>
		return __this;
	}
}
// Method Definition Index: 103717
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR MessagePacker_t8B376022B6293642547D21747B5A836A279FCE7C* MessagePacker_Add_m74594CDEA33FE8B95DFF535707ECDAAE722B33A2 (MessagePacker_t8B376022B6293642547D21747B5A836A279FCE7C* __this, uint32_t ___0_value, const RuntimeMethod* method) 
{
	static bool s_Il2CppMethodInitialized;
	if (!s_Il2CppMethodInitialized)
	{
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&List_1_AddRange_mF51C7242A9710C837B9158D0D120549E49E4FB67_RuntimeMethod_var);
		s_Il2CppMethodInitialized = true;
	}
	ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* V_0 = NULL;
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/MessagePacker.cs:43>
		uint32_t L_0 = ___0_value;
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_1;
		L_1 = BitConverter_GetBytes_m61B5DA2AFDE71BC154C7E0298759972A0A422290(L_0, NULL);
		V_0 = L_1;
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/MessagePacker.cs:44>
		List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B* L_2 = __this->___bytes;
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_3 = V_0;
		NullCheck(L_2);
		List_1_AddRange_mF51C7242A9710C837B9158D0D120549E49E4FB67(L_2, (RuntimeObject*)L_3, List_1_AddRange_mF51C7242A9710C837B9158D0D120549E49E4FB67_RuntimeMethod_var);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/MessagePacker.cs:45>
		return __this;
	}
}
// Method Definition Index: 103718
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR MessagePacker_t8B376022B6293642547D21747B5A836A279FCE7C* MessagePacker_Add_m03F0516B26BB1EFFE4FB78B1F4372D5AFCF1BA00 (MessagePacker_t8B376022B6293642547D21747B5A836A279FCE7C* __this, uint64_t ___0_value, const RuntimeMethod* method) 
{
	static bool s_Il2CppMethodInitialized;
	if (!s_Il2CppMethodInitialized)
	{
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&List_1_AddRange_mF51C7242A9710C837B9158D0D120549E49E4FB67_RuntimeMethod_var);
		s_Il2CppMethodInitialized = true;
	}
	ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* V_0 = NULL;
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/MessagePacker.cs:53>
		uint64_t L_0 = ___0_value;
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_1;
		L_1 = BitConverter_GetBytes_m46CC8E040C5AB40FFDFBA8562779A3C14E95C7F7(L_0, NULL);
		V_0 = L_1;
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/MessagePacker.cs:54>
		List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B* L_2 = __this->___bytes;
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_3 = V_0;
		NullCheck(L_2);
		List_1_AddRange_mF51C7242A9710C837B9158D0D120549E49E4FB67(L_2, (RuntimeObject*)L_3, List_1_AddRange_mF51C7242A9710C837B9158D0D120549E49E4FB67_RuntimeMethod_var);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/MessagePacker.cs:55>
		return __this;
	}
}
// Method Definition Index: 103719
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void MessagePacker__ctor_mAD8BCA310F822C169DB3B9D2766E7A7CC1DC3BE4 (MessagePacker_t8B376022B6293642547D21747B5A836A279FCE7C* __this, const RuntimeMethod* method) 
{
	static bool s_Il2CppMethodInitialized;
	if (!s_Il2CppMethodInitialized)
	{
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&List_1__ctor_mC411581553467A7DB76C06E5E5FCA34E4EC621B9_RuntimeMethod_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B_il2cpp_TypeInfo_var);
		s_Il2CppMethodInitialized = true;
	}
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/MessagePacker.cs:10>
		List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B* L_0 = (List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B*)il2cpp_codegen_object_new(List_1_t7D15BE3246500BBF1A24C24DBF963B89A876255B_il2cpp_TypeInfo_var);
		List_1__ctor_mC411581553467A7DB76C06E5E5FCA34E4EC621B9(L_0, List_1__ctor_mC411581553467A7DB76C06E5E5FCA34E4EC621B9_RuntimeMethod_var);
		__this->___bytes = L_0;
		Il2CppCodeGenWriteBarrier((void**)(&__this->___bytes), (void*)L_0);
		Object__ctor_mE837C6B9FA8C6D5D109F4B2EC885D79919AC0EA2(__this, NULL);
		return;
	}
}
#ifdef __clang__
#pragma clang diagnostic pop
#endif
#ifdef __clang__
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Winvalid-offsetof"
#pragma clang diagnostic ignored "-Wunused-variable"
#endif
// Method Definition Index: 103720
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void NetworkCoroutine_add_ApplicationQuitEvent_m5EB5BD5142562C82E20D3285992E97B3E53F59AA (NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850* __this, Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* ___0_value, const RuntimeMethod* method) 
{
	static bool s_Il2CppMethodInitialized;
	if (!s_Il2CppMethodInitialized)
	{
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07_il2cpp_TypeInfo_var);
		s_Il2CppMethodInitialized = true;
	}
	Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* V_0 = NULL;
	Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* V_1 = NULL;
	Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* V_2 = NULL;
	{
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_0 = __this->___ApplicationQuitEvent;
		V_0 = L_0;
	}

IL_0007:
	{
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_1 = V_0;
		V_1 = L_1;
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_2 = V_1;
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_3 = ___0_value;
		Delegate_t* L_4;
		L_4 = Delegate_Combine_m1F725AEF318BE6F0426863490691A6F4606E7D00(L_2, L_3, NULL);
		V_2 = ((Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07*)CastclassSealed((RuntimeObject*)L_4, Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07_il2cpp_TypeInfo_var));
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07** L_5 = (Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07**)(&__this->___ApplicationQuitEvent);
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_6 = V_2;
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_7 = V_1;
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_8;
		L_8 = InterlockedCompareExchangeImpl<Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07*>(L_5, L_6, L_7);
		V_0 = L_8;
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_9 = V_0;
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_10 = V_1;
		if ((!(((RuntimeObject*)(Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07*)L_9) == ((RuntimeObject*)(Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07*)L_10))))
		{
			goto IL_0007;
		}
	}
	{
		return;
	}
}
// Method Definition Index: 103721
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void NetworkCoroutine_remove_ApplicationQuitEvent_m83FB00B4308FCCFC667918D321CE90173B1BE0D0 (NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850* __this, Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* ___0_value, const RuntimeMethod* method) 
{
	static bool s_Il2CppMethodInitialized;
	if (!s_Il2CppMethodInitialized)
	{
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07_il2cpp_TypeInfo_var);
		s_Il2CppMethodInitialized = true;
	}
	Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* V_0 = NULL;
	Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* V_1 = NULL;
	Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* V_2 = NULL;
	{
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_0 = __this->___ApplicationQuitEvent;
		V_0 = L_0;
	}

IL_0007:
	{
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_1 = V_0;
		V_1 = L_1;
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_2 = V_1;
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_3 = ___0_value;
		Delegate_t* L_4;
		L_4 = Delegate_Remove_m8B7DD5661308FA972E23CA1CC3FC9CEB355504E3(L_2, L_3, NULL);
		V_2 = ((Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07*)CastclassSealed((RuntimeObject*)L_4, Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07_il2cpp_TypeInfo_var));
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07** L_5 = (Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07**)(&__this->___ApplicationQuitEvent);
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_6 = V_2;
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_7 = V_1;
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_8;
		L_8 = InterlockedCompareExchangeImpl<Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07*>(L_5, L_6, L_7);
		V_0 = L_8;
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_9 = V_0;
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_10 = V_1;
		if ((!(((RuntimeObject*)(Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07*)L_9) == ((RuntimeObject*)(Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07*)L_10))))
		{
			goto IL_0007;
		}
	}
	{
		return;
	}
}
// Method Definition Index: 103722
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850* NetworkCoroutine_get_Instance_m3D51EE3F4C290EC7E63A657E79ACE70FEDE693E2 (const RuntimeMethod* method) 
{
	static bool s_Il2CppMethodInitialized;
	if (!s_Il2CppMethodInitialized)
	{
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&GameObject_AddComponent_TisNetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850_m9B4A5819BD52E140749F20D7D4FDDC69D71C5793_RuntimeMethod_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&GameObject_t76FEDD663AB33C991A9C9A23129337651094216F_il2cpp_TypeInfo_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850_il2cpp_TypeInfo_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&Object_tC12DECB6760A7F2CBF65D9DCF18D044C2D97152C_il2cpp_TypeInfo_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&_stringLiteral5515CFD3472FDCAD246FE584B96ECCC34E6D7577);
		s_Il2CppMethodInitialized = true;
	}
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkCoroutine.cs:21>
		NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850* L_0 = ((NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850_StaticFields*)il2cpp_codegen_static_fields_for(NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850_il2cpp_TypeInfo_var))->____instance;
		il2cpp_codegen_runtime_class_init_inline(Object_tC12DECB6760A7F2CBF65D9DCF18D044C2D97152C_il2cpp_TypeInfo_var);
		bool L_1;
		L_1 = Object_op_Implicit_m93896EF7D68FA113C42D3FE2BC6F661FC7EF514A(L_0, NULL);
		if (L_1)
		{
			goto IL_0026;
		}
	}
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkCoroutine.cs:23>
		GameObject_t76FEDD663AB33C991A9C9A23129337651094216F* L_2 = (GameObject_t76FEDD663AB33C991A9C9A23129337651094216F*)il2cpp_codegen_object_new(GameObject_t76FEDD663AB33C991A9C9A23129337651094216F_il2cpp_TypeInfo_var);
		GameObject__ctor_m37D512B05D292F954792225E6C6EEE95293A9B88(L_2, _stringLiteral5515CFD3472FDCAD246FE584B96ECCC34E6D7577, NULL);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkCoroutine.cs:24>
		GameObject_t76FEDD663AB33C991A9C9A23129337651094216F* L_3 = L_2;
		NullCheck(L_3);
		NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850* L_4;
		L_4 = GameObject_AddComponent_TisNetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850_m9B4A5819BD52E140749F20D7D4FDDC69D71C5793(L_3, GameObject_AddComponent_TisNetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850_m9B4A5819BD52E140749F20D7D4FDDC69D71C5793_RuntimeMethod_var);
		((NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850_StaticFields*)il2cpp_codegen_static_fields_for(NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850_il2cpp_TypeInfo_var))->____instance = L_4;
		Il2CppCodeGenWriteBarrier((void**)(&((NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850_StaticFields*)il2cpp_codegen_static_fields_for(NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850_il2cpp_TypeInfo_var))->____instance), (void*)L_4);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkCoroutine.cs:25>
		il2cpp_codegen_runtime_class_init_inline(Object_tC12DECB6760A7F2CBF65D9DCF18D044C2D97152C_il2cpp_TypeInfo_var);
		Object_DontDestroyOnLoad_m4B70C3AEF886C176543D1295507B6455C9DCAEA7(L_3, NULL);
	}

IL_0026:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkCoroutine.cs:27>
		NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850* L_5 = ((NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850_StaticFields*)il2cpp_codegen_static_fields_for(NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850_il2cpp_TypeInfo_var))->____instance;
		return L_5;
	}
}
// Method Definition Index: 103723
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void NetworkCoroutine_SetQuitEvent_m88D78CA7C651BC56FCF0A6B82B8089C9A482B7D6 (NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850* __this, Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* ___0_func, const RuntimeMethod* method) 
{
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkCoroutine.cs:35>
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_0 = __this->___ApplicationQuitEvent;
		if (!L_0)
		{
			goto IL_0009;
		}
	}
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkCoroutine.cs:35>
		return;
	}

IL_0009:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkCoroutine.cs:36>
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_1 = ___0_func;
		NetworkCoroutine_add_ApplicationQuitEvent_m5EB5BD5142562C82E20D3285992E97B3E53F59AA(__this, L_1, NULL);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkCoroutine.cs:37>
		return;
	}
}
// Method Definition Index: 103724
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void NetworkCoroutine_OnApplicationQuit_m0330C242EC132C8B702B45200043BA5F9B184B00 (NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850* __this, const RuntimeMethod* method) 
{
	Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* G_B2_0 = NULL;
	Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* G_B1_0 = NULL;
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkCoroutine.cs:42>
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_0 = __this->___ApplicationQuitEvent;
		Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* L_1 = L_0;
		if (L_1)
		{
			G_B2_0 = L_1;
			goto IL_000b;
		}
		G_B1_0 = L_1;
	}
	{
		return;
	}

IL_000b:
	{
		NullCheck(G_B2_0);
		Action_Invoke_m7126A54DACA72B845424072887B5F3A51FC3808E_inline(G_B2_0, NULL);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkCoroutine.cs:43>
		return;
	}
}
// Method Definition Index: 103725
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void NetworkCoroutine__ctor_mDC8E2AA31D7712F5DB2D8539062877E3F88E4599 (NetworkCoroutine_t9C924DB27A6A80D48EC9E0A44D7B465972376850* __this, const RuntimeMethod* method) 
{
	{
		MonoBehaviour__ctor_m592DB0105CA0BC97AA1C5F4AD27B12D68A3B7C1E(__this, NULL);
		return;
	}
}
#ifdef __clang__
#pragma clang diagnostic pop
#endif
#ifdef __clang__
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Winvalid-offsetof"
#pragma clang diagnostic ignored "-Wunused-variable"
#endif
// Method Definition Index: 103726
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR String_t* NetworkUtils_GetLocalIPv4_m1A79027BA3361FA971A8C48047FC692AA0003558 (const RuntimeMethod* method) 
{
	IPHostEntry_tAAAEB0F40DB9F28BE601B5FE7DA1D76191C94490* V_0 = NULL;
	int32_t V_1 = 0;
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:16>
		String_t* L_0;
		L_0 = Dns_GetHostName_m9290C5F9D0B6B8F259D53F30B7A80C4D4FB77083(NULL);
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:17>
		IPHostEntry_tAAAEB0F40DB9F28BE601B5FE7DA1D76191C94490* L_1;
		L_1 = Dns_GetHostEntry_m08417F96132B4230D46BE63C6B36CD984362ED53(L_0, NULL);
		V_0 = L_1;
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:18>
		V_1 = 0;
		goto IL_0031;
	}

IL_000f:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:21>
		IPHostEntry_tAAAEB0F40DB9F28BE601B5FE7DA1D76191C94490* L_2 = V_0;
		NullCheck(L_2);
		IPAddressU5BU5D_t3AEDF3B94746C9023A4549F878AA47F702C9CD0D* L_3;
		L_3 = IPHostEntry_get_AddressList_m9D14D52EFB41C53C9C4A36D438E1333A99B7AA71_inline(L_2, NULL);
		int32_t L_4 = V_1;
		NullCheck(L_3);
		int32_t L_5 = L_4;
		IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484* L_6 = (L_3)->GetAt(static_cast<il2cpp_array_size_t>(L_5));
		NullCheck(L_6);
		int32_t L_7;
		L_7 = IPAddress_get_AddressFamily_m1CE4BCCE499BD70B22F9E37B3F266F9306A98C21(L_6, NULL);
		if ((!(((uint32_t)L_7) == ((uint32_t)2))))
		{
			goto IL_002d;
		}
	}
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:22>
		IPHostEntry_tAAAEB0F40DB9F28BE601B5FE7DA1D76191C94490* L_8 = V_0;
		NullCheck(L_8);
		IPAddressU5BU5D_t3AEDF3B94746C9023A4549F878AA47F702C9CD0D* L_9;
		L_9 = IPHostEntry_get_AddressList_m9D14D52EFB41C53C9C4A36D438E1333A99B7AA71_inline(L_8, NULL);
		int32_t L_10 = V_1;
		NullCheck(L_9);
		int32_t L_11 = L_10;
		IPAddress_t2F4486449B0D73FF2D3B36A9FE5E9C3F63116484* L_12 = (L_9)->GetAt(static_cast<il2cpp_array_size_t>(L_11));
		NullCheck(L_12);
		String_t* L_13;
		L_13 = VirtualFuncInvoker0< String_t* >::Invoke(3, L_12);
		return L_13;
	}

IL_002d:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:18>
		int32_t L_14 = V_1;
		V_1 = ((int32_t)il2cpp_codegen_add(L_14, 1));
	}

IL_0031:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:18>
		int32_t L_15 = V_1;
		IPHostEntry_tAAAEB0F40DB9F28BE601B5FE7DA1D76191C94490* L_16 = V_0;
		NullCheck(L_16);
		IPAddressU5BU5D_t3AEDF3B94746C9023A4549F878AA47F702C9CD0D* L_17;
		L_17 = IPHostEntry_get_AddressList_m9D14D52EFB41C53C9C4A36D438E1333A99B7AA71_inline(L_16, NULL);
		NullCheck(L_17);
		if ((((int32_t)L_15) < ((int32_t)((int32_t)(((RuntimeArray*)L_17)->max_length)))))
		{
			goto IL_000f;
		}
	}
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:24>
		return (String_t*)NULL;
	}
}
// Method Definition Index: 103727
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR String_t* NetworkUtils_Byte2String_m91C87E353A2A40CB1B841D95C3940ACED833FB30 (ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* ___0_bytes, const RuntimeMethod* method) 
{
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:32>
		Encoding_t65CDEF28CF20A7B8C92E85A4E808920C2465F095* L_0;
		L_0 = Encoding_get_UTF8_m9FA98A53CE96FD6D02982625C5246DD36C1235C9(NULL);
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_1 = ___0_bytes;
		NullCheck(L_0);
		String_t* L_2;
		L_2 = VirtualFuncInvoker1< String_t*, ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* >::Invoke(34, L_0, L_1);
		return L_2;
	}
}
// Method Definition Index: 103728
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* NetworkUtils_String2Byte_m79131B8B36BE624416F3C61F43F2B2ECAB997F82 (String_t* ___0_str, const RuntimeMethod* method) 
{
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:40>
		Encoding_t65CDEF28CF20A7B8C92E85A4E808920C2465F095* L_0;
		L_0 = Encoding_get_UTF8_m9FA98A53CE96FD6D02982625C5246DD36C1235C9(NULL);
		String_t* L_1 = ___0_str;
		NullCheck(L_0);
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_2;
		L_2 = VirtualFuncInvoker1< ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031*, String_t* >::Invoke(17, L_0, L_1);
		return L_2;
	}
}
#ifdef __clang__
#pragma clang diagnostic pop
#endif
#ifdef __clang__
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Winvalid-offsetof"
#pragma clang diagnostic ignored "-Wunused-variable"
#endif
// Method Definition Index: 103732
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* JsonSerializer_Serialize_m452F3F53994131BE92B4BA13CCFFB9B871ABE40F (JsonSerializer_t3D397B466D6F79993C7C5218F0DFDC1CD4258A0A* __this, RuntimeObject* ___0_obj, const RuntimeMethod* method) 
{
	static bool s_Il2CppMethodInitialized;
	if (!s_Il2CppMethodInitialized)
	{
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&JsonMapper_t48F715F5648F382339977CF85BAC5BB93E4D3CF4_il2cpp_TypeInfo_var);
		s_Il2CppMethodInitialized = true;
	}
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:76>
		Encoding_t65CDEF28CF20A7B8C92E85A4E808920C2465F095* L_0;
		L_0 = Encoding_get_UTF8_m9FA98A53CE96FD6D02982625C5246DD36C1235C9(NULL);
		RuntimeObject* L_1 = ___0_obj;
		il2cpp_codegen_runtime_class_init_inline(JsonMapper_t48F715F5648F382339977CF85BAC5BB93E4D3CF4_il2cpp_TypeInfo_var);
		String_t* L_2;
		L_2 = JsonMapper_ToJson_mDCAC3A222E59030B0A50266916D8022BAD97E94C(L_1, NULL);
		NullCheck(L_0);
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_3;
		L_3 = VirtualFuncInvoker1< ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031*, String_t* >::Invoke(17, L_0, L_2);
		return L_3;
	}
}
// Method Definition Index: 103733
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void JsonSerializer__ctor_mE54C739BCA9214978E21631825561FFEF57F1A99 (JsonSerializer_t3D397B466D6F79993C7C5218F0DFDC1CD4258A0A* __this, const RuntimeMethod* method) 
{
	{
		Object__ctor_mE837C6B9FA8C6D5D109F4B2EC885D79919AC0EA2(__this, NULL);
		return;
	}
}
#ifdef __clang__
#pragma clang diagnostic pop
#endif
#ifdef __clang__
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Winvalid-offsetof"
#pragma clang diagnostic ignored "-Wunused-variable"
#endif
// Method Definition Index: 103734
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* BinarySerializer_Serialize_m42EF83163A2C6FEEF58A28F552144B6F0B6FEB41 (BinarySerializer_t2B6C869613EE1893C94FBE8F8D59BB053E7C7EB8* __this, RuntimeObject* ___0_obj, const RuntimeMethod* method) 
{
	static bool s_Il2CppMethodInitialized;
	if (!s_Il2CppMethodInitialized)
	{
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&BinaryFormatter_t5A79B3E3328D1B8FDE8C57D1E17668AD47A4466F_il2cpp_TypeInfo_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&IDisposable_t030E0496B4E0E4E4F086825007979AF51F7248C5_il2cpp_TypeInfo_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2_il2cpp_TypeInfo_var);
		s_Il2CppMethodInitialized = true;
	}
	BinaryFormatter_t5A79B3E3328D1B8FDE8C57D1E17668AD47A4466F* V_0 = NULL;
	MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2* V_1 = NULL;
	ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* V_2 = NULL;
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:89>
		RuntimeObject* L_0 = ___0_obj;
		if (!L_0)
		{
			goto IL_0010;
		}
	}
	{
		RuntimeObject* L_1 = ___0_obj;
		NullCheck(L_1);
		Type_t* L_2;
		L_2 = Object_GetType_mE10A8FC1E57F3DF29972CCBC026C2DC3942263B3(L_1, NULL);
		NullCheck(L_2);
		bool L_3;
		L_3 = VirtualFuncInvoker0< bool >::Invoke(19, L_2);
		if (L_3)
		{
			goto IL_0012;
		}
	}

IL_0010:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:90>
		return (ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031*)NULL;
	}

IL_0012:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:91>
		BinaryFormatter_t5A79B3E3328D1B8FDE8C57D1E17668AD47A4466F* L_4 = (BinaryFormatter_t5A79B3E3328D1B8FDE8C57D1E17668AD47A4466F*)il2cpp_codegen_object_new(BinaryFormatter_t5A79B3E3328D1B8FDE8C57D1E17668AD47A4466F_il2cpp_TypeInfo_var);
		BinaryFormatter__ctor_m484DBB5D742624C3A8190921A85458BCECBB1705(L_4, NULL);
		V_0 = L_4;
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:92>
		MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2* L_5 = (MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2*)il2cpp_codegen_object_new(MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2_il2cpp_TypeInfo_var);
		MemoryStream__ctor_m8F3BAE0B48E65BAA13C52FB020E502B3EA22CA6B(L_5, NULL);
		V_1 = L_5;
	}
	{
		auto __finallyBlock = il2cpp::utils::Finally([&]
		{

FINALLY_002f:
			{
				{
					MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2* L_6 = V_1;
					if (!L_6)
					{
						goto IL_0038;
					}
				}
				{
					MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2* L_7 = V_1;
					NullCheck(L_7);
					InterfaceActionInvoker0::Invoke(0, IDisposable_t030E0496B4E0E4E4F086825007979AF51F7248C5_il2cpp_TypeInfo_var, L_7);
				}

IL_0038:
				{
					return;
				}
			}
		});
		try
		{
			//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:94>
			BinaryFormatter_t5A79B3E3328D1B8FDE8C57D1E17668AD47A4466F* L_8 = V_0;
			MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2* L_9 = V_1;
			RuntimeObject* L_10 = ___0_obj;
			NullCheck(L_8);
			BinaryFormatter_Serialize_mF365DA7FA76E03707336375616D757397CF2992E(L_8, L_9, L_10, NULL);
			//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:95>
			MemoryStream_tAAED1B42172E3390584E4194308AB878E786AAC2* L_11 = V_1;
			NullCheck(L_11);
			ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_12;
			L_12 = VirtualFuncInvoker0< ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* >::Invoke(40, L_11);
			//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:96>
			V_2 = L_12;
			goto IL_0039;
		}
		catch(Il2CppExceptionWrapper& e)
		{
			__finallyBlock.StoreException(e.ex);
		}
	}

IL_0039:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:98>
		ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* L_13 = V_2;
		return L_13;
	}
}
// Method Definition Index: 103736
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR void BinarySerializer__ctor_m6B25DACFF2A2EDE55C157198B5DB9E933AF52B2D (BinarySerializer_t2B6C869613EE1893C94FBE8F8D59BB053E7C7EB8* __this, const RuntimeMethod* method) 
{
	{
		Object__ctor_mE837C6B9FA8C6D5D109F4B2EC885D79919AC0EA2(__this, NULL);
		return;
	}
}
#ifdef __clang__
#pragma clang diagnostic pop
#endif
#ifdef __clang__
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Winvalid-offsetof"
#pragma clang diagnostic ignored "-Wunused-variable"
#endif
// Method Definition Index: 103737
IL2CPP_EXTERN_C IL2CPP_METHOD_ATTR RuntimeObject* SerializerFactory_Create_mFC09C1E871B7E4539EBE66B0703766DC731342AA (const RuntimeMethod* method) 
{
	static bool s_Il2CppMethodInitialized;
	if (!s_Il2CppMethodInitialized)
	{
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&JsonSerializer_t3D397B466D6F79993C7C5218F0DFDC1CD4258A0A_il2cpp_TypeInfo_var);
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&SerializerFactory_t1966D5EC11BE54DCDABDBB90926D01CFF7720027_il2cpp_TypeInfo_var);
		s_Il2CppMethodInitialized = true;
	}
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:128>
		RuntimeObject* L_0 = ((SerializerFactory_t1966D5EC11BE54DCDABDBB90926D01CFF7720027_StaticFields*)il2cpp_codegen_static_fields_for(SerializerFactory_t1966D5EC11BE54DCDABDBB90926D01CFF7720027_il2cpp_TypeInfo_var))->____Serializer;
		if (L_0)
		{
			goto IL_0011;
		}
	}
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:130>
		JsonSerializer_t3D397B466D6F79993C7C5218F0DFDC1CD4258A0A* L_1 = (JsonSerializer_t3D397B466D6F79993C7C5218F0DFDC1CD4258A0A*)il2cpp_codegen_object_new(JsonSerializer_t3D397B466D6F79993C7C5218F0DFDC1CD4258A0A_il2cpp_TypeInfo_var);
		JsonSerializer__ctor_mE54C739BCA9214978E21631825561FFEF57F1A99(L_1, NULL);
		((SerializerFactory_t1966D5EC11BE54DCDABDBB90926D01CFF7720027_StaticFields*)il2cpp_codegen_static_fields_for(SerializerFactory_t1966D5EC11BE54DCDABDBB90926D01CFF7720027_il2cpp_TypeInfo_var))->____Serializer = L_1;
		Il2CppCodeGenWriteBarrier((void**)(&((SerializerFactory_t1966D5EC11BE54DCDABDBB90926D01CFF7720027_StaticFields*)il2cpp_codegen_static_fields_for(SerializerFactory_t1966D5EC11BE54DCDABDBB90926D01CFF7720027_il2cpp_TypeInfo_var))->____Serializer), (void*)L_1);
	}

IL_0011:
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/Tools/NetworkUtils.cs:132>
		RuntimeObject* L_2 = ((SerializerFactory_t1966D5EC11BE54DCDABDBB90926D01CFF7720027_StaticFields*)il2cpp_codegen_static_fields_for(SerializerFactory_t1966D5EC11BE54DCDABDBB90926D01CFF7720027_il2cpp_TypeInfo_var))->____Serializer;
		return L_2;
	}
}
#ifdef __clang__
#pragma clang diagnostic pop
#endif
#ifdef __clang__
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Winvalid-offsetof"
#pragma clang diagnostic ignored "-Wunused-variable"
#endif
#ifdef __clang__
#pragma clang diagnostic pop
#endif
#ifdef __clang__
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Winvalid-offsetof"
#pragma clang diagnostic ignored "-Wunused-variable"
#endif
#ifdef __clang__
#pragma clang diagnostic pop
#endif
#ifdef __clang__
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Winvalid-offsetof"
#pragma clang diagnostic ignored "-Wunused-variable"
#endif
#ifdef __clang__
#pragma clang diagnostic pop
#endif
#ifdef __clang__
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Winvalid-offsetof"
#pragma clang diagnostic ignored "-Wunused-variable"
#endif
#ifdef __clang__
#pragma clang diagnostic pop
#endif
#ifdef __clang__
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Winvalid-offsetof"
#pragma clang diagnostic ignored "-Wunused-variable"
#endif
#ifdef __clang__
#pragma clang diagnostic pop
#endif
// Method Definition Index: 103671
IL2CPP_MANAGED_FORCE_INLINE IL2CPP_METHOD_ATTR void CallBack_Invoke_m8E4A7C1434784FC2F83B0360EE64FA1B802FE7DF_inline (CallBack_tB1451B9BE0D25A609A8EC77AC1EC97770F0A9854* __this, ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031* ___0_data, const RuntimeMethod* method) 
{
	typedef void (*FunctionPointerType) (RuntimeObject*, ByteU5BU5D_tA6237BF417AE52AD70CFB4EF24A7A82613DF9031*, const RuntimeMethod*);
	((FunctionPointerType)__this->___invoke_impl)((Il2CppObject*)__this->___method_code, ___0_data, reinterpret_cast<RuntimeMethod*>(__this->___method));
}
// Method Definition Index: 103674
IL2CPP_MANAGED_FORCE_INLINE IL2CPP_METHOD_ATTR int32_t NetworkSession_get_CurState_mDAEA71503DE11AAE79ACDCC3ACA2A1F654630B17_inline (const RuntimeMethod* method) 
{
	static bool s_Il2CppMethodInitialized;
	if (!s_Il2CppMethodInitialized)
	{
		il2cpp_codegen_initialize_runtime_metadata((uintptr_t*)&NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var);
		s_Il2CppMethodInitialized = true;
	}
	{
		//<source_info:D:/xreal/Assets/Samples/XREAL XR Plugin/3.1.0/Camera Features/FirstPersonStreammingCast/Network/NetworkSession.cs:40>
		il2cpp_codegen_runtime_class_init_inline(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var);
		int32_t L_0 = ((NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_StaticFields*)il2cpp_codegen_static_fields_for(NetworkSession_tB952A419C78CE08AA4CDF92AD87B05B69BFB7AC0_il2cpp_TypeInfo_var))->___m_CurState;
		return L_0;
	}
}
// Method Definition Index: 875
IL2CPP_MANAGED_FORCE_INLINE IL2CPP_METHOD_ATTR void Action_Invoke_m7126A54DACA72B845424072887B5F3A51FC3808E_inline (Action_tD00B0A84D7945E50C2DFFC28EFEE6ED44ED2AD07* __this, const RuntimeMethod* method) 
{
	typedef void (*FunctionPointerType) (RuntimeObject*, const RuntimeMethod*);
	((FunctionPointerType)__this->___invoke_impl)((Il2CppObject*)__this->___method_code, reinterpret_cast<RuntimeMethod*>(__this->___method));
}
// Method Definition Index: 58859
IL2CPP_MANAGED_FORCE_INLINE IL2CPP_METHOD_ATTR IPAddressU5BU5D_t3AEDF3B94746C9023A4549F878AA47F702C9CD0D* IPHostEntry_get_AddressList_m9D14D52EFB41C53C9C4A36D438E1333A99B7AA71_inline (IPHostEntry_tAAAEB0F40DB9F28BE601B5FE7DA1D76191C94490* __this, const RuntimeMethod* method) 
{
	{
		IPAddressU5BU5D_t3AEDF3B94746C9023A4549F878AA47F702C9CD0D* L_0 = __this->___addressList;
		return L_0;
	}
}
