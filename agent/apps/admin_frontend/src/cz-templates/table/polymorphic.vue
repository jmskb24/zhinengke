<script setup>
import { computed, reactive, ref, onMounted } from "vue";
import nomalDialog from "@/components/dialog/nomalDialog.vue";
import { Delete, RefreshRight } from "@element-plus/icons-vue";
import { ElMessage, ElMessageBox } from "element-plus";
//引用组件
const queryForm = ref(null);
const detailForm = ref(null);
const validateFunc = {
  detailForm: {
    checkAge(rule, value, callback) {
      if (!value) {
        return callback(new Error("Please input the age"));
      }
      if (!Number.isInteger(value)) {
        callback(new Error("Please input digits"));
      } else {
        if (value < 18) {
          callback(new Error("Age must be greater than 18"));
        } else {
          callback();
        }
      }
    },
  },
};
const data = reactive({
  //表格数据
  list: [
    {
      id: 1,
      date: "2016-05-03",
      name: "Tom",
      isMate: true,
      address: "No. 189, Grove St, Los Angeles",
      age: 20,
    },
    {
      id: 2,
      date: "2016-05-02",
      name: "Json",
      isMate: true,
      address: "No. 189, Grove St, Los Angeles",
      age: 20,
    },
    {
      id: 3,
      date: "2016-05-04",
      name: "Nana",
      isMate: false,
      address: "No. 189, Grove St, Los Angeles",
      age: 20,
    },
    {
      id: 4,
      date: "2016-05-01",
      name: "Lucy",
      isMate: false,
      address: "No. 189, Grove St, Los Angeles",
      age: 20,
    },
  ],
  //查询表单
  queryForm: {
    name: "",
    pageSize: computed(() => data.pagination.pageSize),
    pageNum: computed(() => data.pagination.pageNum),
  },
  //新增/编辑表单
  detailForm: {
    id: null,
    name: "",
    isMate: false,
    address: "",
    age: 20,
  },
  //表格筛选规则
  filters: {
    //名字的筛选,根据数据动态生成
    name: computed(() =>
      data.list.map((item) => ({ text: item.name, value: item.name }))
    ),
  },
  //分页
  pagination: {
    total: computed(() => data.list.length),
    pageNum: 1,
    pageSize: 20,
  },
  //状态
  modal: {
    dialogmodal: {
      // 弹窗
      title: "新增客户类型", // 弹窗标题
      isVisible: false, // 弹窗是否可见
      type: "add", // 弹窗类型：add（新增）/edit（编辑）
    },
  },
  // 新增/编辑表单验证规则
  rules: {
    detailForm: {
      name: [
        { required: true, message: "请输入姓名", trigger: "blur" },
        {
          min: 3,
          max: 5,
          message: "姓名长度必须在3到5个字符之间",
          trigger: "blur",
        },
      ],
      isMate: [
        { required: true, message: "请选择是否是配偶", trigger: "change" },
      ],
      age: [
        { required: true, message: "请输入年龄", trigger: "blur" },
        {
          min: 18,
          max: 60,
          message: "年龄必须在18到60岁之间",
          trigger: "blur",
        },
        { validator: validateFunc.detailForm.checkAge, trigger: "blur" },
      ],
    },
  },
  //全局状态管理
  store: {},
});
const func = {
  //改成js格式
  filterHandler(value, row, column) {
    const property = column["property"];
    return row[property] === value;
  },
  //表格选中项改变时触发
  handleSelectionChange(val) {
    console.log("selection-change");
  },
  //每页条数改变时，更新分页信息并重新获取数据
  handleSizeChange(val) {
    data.pagination.pageSize = val;
    func.getData();
    console.log(`每页 ${val} 条`);
  },
  // 分页切换
  handleCurrentChange(val) {
    data.pagination.pageNum = val;
    func.getData();
    console.log(`当前页: ${val}`);
  },
  beforeChange() {
    console.log("beforeChange");
  },
  // 新增/编辑弹窗
  openDialog(type, row) {
    data.modal.dialogmodal.type = type;
    if (type === "add") {
      data.modal.dialogmodal.title = "新增用户";
      data.detailForm = {
        id: null,
        name: "",
        address: "",
        isMate: false,
      };
    } else if (type === "edit") {
      data.modal.dialogmodal.title = "编辑用户";
      data.detailForm = {
        id: row.id,
        name: row.name,
        address: row.address,
        isMate: row.isMate,
      };
    }
    data.modal.dialogmodal.isVisible = true;
  },
  // 关闭弹窗
  closeDialog() {
    data.modal.dialogmodal.isVisible = false;
  },
  //模拟请求数据
  async getData() {
    try {
      const params = data.queryForm;
      const testdata = data.list;
      const res = await new Promise((resolve, reject) => {
        setTimeout(() => {
          const res = {
            data: {
              code: 200,
              msg: "请求成功",
              data: {
                list: testdata,
              },
            },
          };
          resolve(res);
        }, 150);
      });
      if (res.data.code === 200) {
        data.list = res.data.data;
      } else {
        console.log(res, "请求失败");
      }
    } catch (err) {
      console.log(err, "请求失败");
    }
  },
  //查询表单重置
  resetQueryForm() {
    queryForm.value.resetFields();
  },
  //新增/编辑表单重置
  resetDetailForm() {
    detailForm.value.resetFields();
  },
  async add() {
    try {
      const res = {
        data: {
          code: "200",
          msg: "新增成功",
          data: {},
        },
      };
      if (res.data.code === 200) {
      } else {
        console.log(res, "新增失败");
      }
    } catch (err) {
      console.log(err, "新增失败");
    }
  },
  async updata() {},
  async updataStatus() {},
};

onMounted(() => {
  func.getData();
});
</script>

<template>
  <div class="query-form-block">
    <div class="query-form-title">搜索条件</div>
    <el-form
      ref="queryForm"
      :label-position="right"
      label-width="auto"
      :model="formLabelAlign"
      class="query-form">
      <div class="form-item">
        <el-form-item label="Name">
          <el-input
            v-model="data.queryForm.name"
            placeholder="Name"
            clearable />
        </el-form-item>
      </div>
    </el-form>
    <div class="query-form-btn">
      <el-button type="primary" size="large" @click="func.getData"
        >查询</el-button
      >
      <el-button type="primary" size="large" @click="func.resetQueryForm" plain
        >重置</el-button
      >
    </div>
  </div>
  <div class="table-block">
    <div class="handle-block">
      <el-button
        type="primary"
        size="large"
        plain
        @click="func.openDialog('add')"
        >新增<span class="icon">&#xe62b;</span></el-button
      >
      <el-button type="primary" size="large" plain
        >批量删除
        <span class="icon"
          ><el-icon><Delete /></el-icon></span
      ></el-button>
      <el-button type="primary" size="large" plain
        >刷新数据
        <span class="icon"
          ><el-icon><RefreshRight /></el-icon></span
      ></el-button>
    </div>
    <el-table
      :data="data.list"
      style="width: 100%"
      selection-change="handleSelectionChange"
      defult-sort="{prop: 'date', order: 'ascending'}"
      row-key="id"
      row-class-name="table-row-class"
      cell-class-name="table-cell-class"
      header-row-class-name="table-header-row-class"
      header-cell-class-name="table-header-cell-class">
      <el-table-column type="selection" width="55" />
      <el-table-column prop="date" label="Date" width="180" sortable />
      <el-table-column
        prop="name"
        label="Name"
        width="180"
        :filters="data.filters.name"
        :filter-method="func.filterHandler" />
      <el-table-column
        prop="address"
        label="Address"
        min-width="180"
        show-overflow-tooltip />
      <el-table-column>
        <template #header>
          <div>是否启用</div>
        </template>
        <template #default="scope">
          <div>
            <el-switch
              v-model="scope.row.isMate"
              :before-change="func.beforeChange"
              class="ml-2"
              style="
                --el-switch-on-color: #13ce66;
                --el-switch-off-color: #909399;
              " />
          </div>
        </template>
      </el-table-column>
      <el-table-column>
        <template #header>
          <div class="handle-col-title">操作</div>
        </template>
        <template #default="scope">
          <div class="handle-col-content">
            <el-button type="info" size="mini" text>查看</el-button>
            <el-button
              type="primary"
              size="mini"
              text
              @click="func.openDialog('edit', scope.row)"
              >编辑</el-button
            >
            <el-button type="danger" size="mini" text>删除</el-button>
          </div>
        </template>
      </el-table-column>
    </el-table>
    <div class="pagination-block">
      <el-pagination
        :page-size="data.pagination.pageSize"
        layout="total, sizes, prev, pager, next, jumper"
        :total="data.list.length"
        @size-change="func.handleSizeChange"
        @current-change="func.handleCurrentChange" />
    </div>
  </div>
  <nomalDialog :props-data="data.modal.dialogmodal">
    <div class="detail-form-block">
      <el-form
        ref="detailForm"
        :rules="data.rules.detailForm"
        :label-position="right"
        label-width="auto"
        :model="formLabelAlign"
        class="detail-form">
        <div class="detail-form-item">
          <el-form-item label="Name" prop="name">
            <el-input
              v-model="data.detailForm.name"
              placeholder="Name"
              clearable />
          </el-form-item>
        </div>
        <div class="detail-form-item">
          <el-form-item label="Address" prop="address">
            <el-input
              v-model="data.detailForm.address"
              placeholder="Address"
              clearable />
          </el-form-item>
        </div>
        <div class="detail-form-item">
          <el-form-item label="IsMate" prop="isMate">
            <el-switch
              v-model="data.detailForm.isMate"
              :before-change="func.beforeChange"
              class="ml-2"
              style="
                --el-switch-on-color: #13ce66;
                --el-switch-off-color: #909399;
              " />
          </el-form-item>
        </div>
        <div class="detail-form-item">
          <el-form-item label="Age" prop="age">
            <el-input-number
              v-model="data.detailForm.age"
              :min="1"
              :max="100"
              controls-position="right" />
          </el-form-item>
        </div>
      </el-form>
      <div class="query-form-btn">
        <el-button type="primary" size="large" plain @click="func.closeDialog"
          >取消</el-button
        >
        <el-button type="primary" size="large">确定</el-button>
      </div>
    </div>
  </nomalDialog>
</template>

<style scoped lang="scss">
.query-form-block {
  height: fit-content;
  width: 100%;
  padding: 15px;
  background-color: #ffffff;
  margin-bottom: 15px;
  .query-form-title {
    font-size: 17px;
    line-height: 25.5px;
    color: #232427;
    margin-bottom: 10px;
  }
  .query-form {
    width: 100%;
    display: flex;
    flex-wrap: wrap;
    align-items: flex-start;
    .form-item {
      width: 335px;
      margin-right: 50px;
      font-size: 14px;
      :deep(.el-form-item__label) {
        line-height: 40px;
      }
      :deep(.el-input__wrapper) {
        padding: 5px 11px;
      }
      :deep(.el-select__wrapper) {
        min-height: 40px;
      }
    }
  }
  .query-form-btn {
    margin-top: 10px;
    display: flex;
    justify-content: flex-end;
  }
}

.table-block {
  height: fit-content;
  width: 100%;
  background-color: #ffffff;
  padding: 15px;
}
.handle-block {
  padding: 0px 0px 10px 0px;
}

//deep穿透
:deep(.table-row-class) {
  height: 48px;
  font-size: 14px;
  color: #232427;
}
:deep(.table-cell-class) {
  text-align: left;
  color: #232427;
}
:deep(.table-header-row-class) {
  height: 50px;
  background-color: #fafafa;
  font-size: 14px;
  color: #232427;
}
:deep(.table-header-cell-class) {
  text-align: left;
  color: #232427;
}
.handle-col-title {
  font-size: 14px;
  text-align: center;
}
.handle-col-content {
  display: flex;
  gap: 10px;
  justify-content: center;
}
.pagination-block {
  width: 100%;
  margin-top: 10px;
  display: flex;
  justify-content: flex-end;
}
.pagination-block .demonstration {
  margin-bottom: 16px;
}
.icon {
  margin-left: 5px;
  font-size: 16px;
}
.detail-form-block {
  height: fit-content;
  padding: 15px;
  background-color: #ffffff;
  margin-bottom: 15px;
  .detail-form {
    width: 100%;
    .detail-form-item {
      width: 350px;
      margin-right: 50px;
      font-size: 14px;
      :deep(.el-form-item__label) {
        line-height: 40px;
        height: 40px;
      }
      :deep(.el-input__wrapper) {
        padding: 5px 11px;
      }
      :deep(.el-select__wrapper) {
        min-height: 40px;
      }
      :deep(.el-input-number__increase) {
        height: 50%;
      }
      :deep(.el-input-number__decrease) {
        height: 50%;
      }
    }
  }
  .query-form-btn {
    margin-top: 10px;
    display: flex;
    justify-content: flex-end;
  }
}
</style>
